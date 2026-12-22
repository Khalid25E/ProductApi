using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ProductsApi.Data;
using ProductsApi.DTOs;
using ProductsApi.Extensions;
using ProductsApi.Models;
using ProductsApi.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ProductsApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private const string PurposeVerifyAccount = "VerifyAccount";
        private const string PurposeResetPassword = "ResetPassword";
        private const int MaxOtpAttempts = 5;
        private const int ResendCooldownSeconds = 60;

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ISmsProxyService _smsProxyService;
        private readonly IConfiguration _config;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            AppDbContext context,
            IEmailService emailService,
            ISmsProxyService smsProxyService,
            IConfiguration config)
        {
            _userManager = userManager;
            _context = context;
            _emailService = emailService;
            _smsProxyService = smsProxyService;
            _config = config;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var existingUser = await _userManager.FindByEmailAsync(normalizedEmail);
            if (existingUser != null)
            {
                return BadRequest(new { message = "البريد الإلكتروني مسجل مسبقاً." });
            }

            // تنظيف والتحقق من رقم الجوال (إن أُرسل)
            string? fullPhoneNumber = null;
            string? smsPhone = null;
            string normalizedCountryCode = NormalizeCountryCode(dto.CountryCode);

            if (!string.IsNullOrWhiteSpace(dto.PhoneNumber))
            {
                if (!TryValidateAndNormalizePhone(dto.PhoneNumber, normalizedCountryCode, out var localPhone, out var phoneError))
                {
                    return BadRequest(new { message = phoneError });
                }

                fullPhoneNumber = $"{normalizedCountryCode}{localPhone}";
                smsPhone = normalizedCountryCode == "+967" ? localPhone : fullPhoneNumber;
            }

            var store = new Store
            {
                Name = string.IsNullOrWhiteSpace(dto.StoreName) ? "متجري" : dto.StoreName.Trim(),
                Currency = string.IsNullOrWhiteSpace(dto.Currency) ? "ر.ي" : dto.Currency.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _context.Stores.Add(store);
            await _context.SaveChangesAsync();

            var user = new ApplicationUser
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                PhoneNumber = fullPhoneNumber,
                FullName = dto.FullName?.Trim() ?? string.Empty,
                StoreId = store.Id,
                IsActive = true,
                IsEmailVerified = false,
                EmailConfirmed = false,
                CanGiveDiscount = true,
                CanSellOnCredit = true,
                CanManageProducts = true,
                CanViewCostAndProfit = true,
                CanViewAllInvoices = true
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
            {
                _context.Stores.Remove(store);
                await _context.SaveChangesAsync();
                return BadRequest(result.Errors);
            }

            await _userManager.AddToRoleAsync(user, "Owner");

            var code = await CreateOtpRecordAsync(normalizedEmail, PurposeVerifyAccount);

            // قناة الإرسال الذكية: SMS عبر Firebase إذا وُجد رقم صالح وSmsProxy مفعّل، مع Fallback تلقائي إلى Gmail
            if (smsPhone != null && _smsProxyService.IsEnabled)
            {
                var smsQueued = await _smsProxyService.QueueOtpSmsAsync(
                    smsPhone,
                    normalizedCountryCode,
                    user.FullName,
                    store.Name,
                    code);

                if (smsQueued)
                {
                    return Ok(new
                    {
                        message = "تم إنشاء الحساب بنجاح. تم إرسال رمز التأكيد عبر رسالة نصية SMS.",
                        requiresVerification = true,
                        email = normalizedEmail,
                        phoneNumber = fullPhoneNumber,
                        deliveryChannel = "sms"
                    });
                }
            }

            var emailSent = await _emailService.SendOtpEmailAsync(normalizedEmail, code, PurposeVerifyAccount);

            if (!emailSent)
            {
                return Ok(new
                {
                    message = "تم إنشاء الحساب. تم تسجيل رمز التحقق في السجل لوضع التجربة.",
                    requiresVerification = true,
                    email = normalizedEmail,
                    phoneNumber = fullPhoneNumber,
                    deliveryChannel = "email",
                    devOtp = code
                });
            }

            return Ok(new
            {
                message = "تم إنشاء الحساب بنجاح. يرجى التحقق من بريدك الإلكتروني لإدخال رمز التأكيد.",
                requiresVerification = true,
                email = normalizedEmail,
                phoneNumber = fullPhoneNumber,
                deliveryChannel = "email"
            });
        }

        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp(VerifyOtpDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _userManager.FindByEmailAsync(normalizedEmail);
            if (user == null)
            {
                return BadRequest(new { message = "المستخدم غير موجود." });
            }

            var otpError = await ValidateOtpAsync(normalizedEmail, dto.Code.Trim(), PurposeVerifyAccount, markAsUsed: true);
            if (otpError != null)
            {
                return BadRequest(new { message = otpError });
            }

            user.IsEmailVerified = true;
            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);

            var session = await BuildAuthResponseAsync(user);
            return Ok(new
            {
                message = "تم تأكيد الحساب بنجاح.",
                session.token,
                session.accessToken,
                session.email,
                session.fullName,
                session.role,
                session.storeId,
                session.storeName,
                session.currency,
                session.permissions
            });
        }

        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp(ResendOtpDto dto)
        {
            var purpose = NormalizePurpose(dto.Purpose);
            if (purpose == null)
            {
                return BadRequest(new { message = "غرض الرمز غير صالح. يجب أن يكون VerifyAccount أو ResetPassword." });
            }

            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _userManager.FindByEmailAsync(normalizedEmail);

            if (user == null)
            {
                return Ok(new { message = "إذا كان البريد مسجلاً، فقد تم إرسال رمز تحقق جديد." });
            }

            if (purpose == PurposeVerifyAccount && user.IsEmailVerified)
            {
                return BadRequest(new { message = "الحساب مؤكد بالفعل." });
            }

            // حماية Rate Limit: 60 ثانية بين كل إعادة إرسال لنفس المستخدم
            var latestOtp = await _context.OtpCodes
                .AsNoTracking()
                .Where(o => o.Email == normalizedEmail && o.Purpose == purpose)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            if (latestOtp != null)
            {
                var elapsedSeconds = (DateTime.UtcNow - latestOtp.CreatedAt).TotalSeconds;
                if (elapsedSeconds < ResendCooldownSeconds)
                {
                    var remainingSeconds = (int)Math.Ceiling(ResendCooldownSeconds - elapsedSeconds);
                    return StatusCode(StatusCodes.Status429TooManyRequests, new
                    {
                        message = $"يرجى الانتظار {remainingSeconds} ثانية قبل إعادة إرسال الرمز.",
                        retryAfterSeconds = remainingSeconds
                    });
                }
            }

            var requestedChannel = dto.Channel?.Trim().ToLowerInvariant();
            var forceEmail = purpose == PurposeResetPassword || requestedChannel == "email";

            var code = await CreateOtpRecordAsync(normalizedEmail, purpose);

            if (!forceEmail && !string.IsNullOrWhiteSpace(user.PhoneNumber) && _smsProxyService.IsEnabled)
            {
                var store = await _context.Stores.FindAsync(user.StoreId);
                var (countryCode, smsPhone) = SplitStoredPhoneForSms(user.PhoneNumber);

                var smsQueued = await _smsProxyService.QueueOtpSmsAsync(
                    smsPhone,
                    countryCode,
                    user.FullName,
                    store?.Name ?? "متجري",
                    code);

                if (smsQueued)
                {
                    return Ok(new
                    {
                        message = "تم إرسال رمز تحقق جديد عبر رسالة نصية SMS.",
                        email = normalizedEmail,
                        deliveryChannel = "sms"
                    });
                }
            }

            var emailSent = await _emailService.SendOtpEmailAsync(normalizedEmail, code, purpose);

            if (!emailSent)
            {
                return Ok(new
                {
                    message = "تم إنشاء رمز تحقق جديد (وضع التجربة بدون SMTP).",
                    email = normalizedEmail,
                    deliveryChannel = "email",
                    devOtp = code
                });
            }

            return Ok(new
            {
                message = "تم إرسال رمز تحقق جديد إلى بريدك الإلكتروني.",
                email = normalizedEmail,
                deliveryChannel = "email"
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _userManager.FindByEmailAsync(normalizedEmail);
            if (user == null || !await _userManager.CheckPasswordAsync(user, dto.Password))
            {
                return Unauthorized(new { message = "البريد الإلكتروني أو كلمة المرور غير صحيحة" });
            }

            if (!user.IsActive)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    code = "ACCOUNT_DISABLED",
                    message = "تم إيقاف هذا الحساب. يرجى التواصل مع مدير المتجر."
                });
            }

            if (!user.IsEmailVerified)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    code = "EMAIL_NOT_VERIFIED",
                    message = "يرجى تأكيد حسابك أولاً"
                });
            }

            var session = await BuildAuthResponseAsync(user);
            return Ok(session);
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _userManager.FindByEmailAsync(normalizedEmail);

            if (user == null)
            {
                return Ok(new { message = "إذا كان البريد الإلكتروني مسجلاً لدينا، فقد تم إرسال رمز إعادة تعيين كلمة المرور." });
            }

            var (code, emailSent) = await GenerateAndSendOtpAsync(normalizedEmail, PurposeResetPassword);

            if (!emailSent)
            {
                return Ok(new
                {
                    message = "تم إنشاء رمز إعادة تعيين كلمة المرور (وضع التجربة بدون SMTP).",
                    email = normalizedEmail,
                    devOtp = code
                });
            }

            return Ok(new
            {
                message = "تم إرسال رمز إعادة تعيين كلمة المرور إلى بريدك الإلكتروني.",
                email = normalizedEmail
            });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await _userManager.FindByEmailAsync(normalizedEmail);
            if (user == null)
            {
                return BadRequest(new { message = "رمز التحقق غير صحيح أو منتهي الصلاحية." });
            }

            var otpError = await ValidateOtpAsync(normalizedEmail, dto.Code.Trim(), PurposeResetPassword, markAsUsed: false);
            if (otpError != null)
            {
                return BadRequest(new { message = otpError });
            }

            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetResult = await _userManager.ResetPasswordAsync(user, resetToken, dto.NewPassword);
            if (!resetResult.Succeeded)
            {
                return BadRequest(resetResult.Errors);
            }

            var latestOtp = await _context.OtpCodes
                .Where(o => o.Email == normalizedEmail && o.Purpose == PurposeResetPassword && !o.IsUsed)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            if (latestOtp != null)
            {
                latestOtp.IsUsed = true;
                await _context.SaveChangesAsync();
            }

            return Ok(new { message = "تم إعادة تعيين كلمة المرور بنجاح." });
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var userId = User.GetUserId();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Unauthorized(new { message = "المستخدم غير موجود." });
            }

            if (!user.IsActive)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    code = "ACCOUNT_DISABLED",
                    message = "تم إيقاف هذا الحساب. يرجى التواصل مع مدير المتجر."
                });
            }

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? "Cashier";
            var isOwner = string.Equals(role, "Owner", StringComparison.OrdinalIgnoreCase);
            var store = await _context.Stores.FindAsync(user.StoreId);

            return Ok(new
            {
                userId = user.Id,
                fullName = user.FullName ?? string.Empty,
                email = user.Email ?? string.Empty,
                role,
                isActive = user.IsActive,
                storeId = user.StoreId,
                storeName = store?.Name ?? "متجري",
                currency = store?.Currency ?? "ر.ي",
                permissions = new StaffPermissionsDto
                {
                    CanGiveDiscount = isOwner || user.CanGiveDiscount,
                    CanSellOnCredit = isOwner || user.CanSellOnCredit,
                    CanManageProducts = isOwner || user.CanManageProducts,
                    CanViewCostAndProfit = isOwner || user.CanViewCostAndProfit,
                    CanViewAllInvoices = isOwner || user.CanViewAllInvoices
                }
            });
        }

        [HttpPost("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
        {
            var userId = User.GetUserId();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound(new { message = "المستخدم غير موجود." });
            }

            var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            return Ok(new { message = "تم تغيير كلمة المرور بنجاح." });
        }

        [HttpDelete("delete-account")]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> DeleteAccount([FromBody] DeleteAccountDto dto)
        {
            var userId = User.GetUserId();
            var storeId = User.GetStoreId();

            var owner = await _userManager.FindByIdAsync(userId);
            if (owner == null || owner.StoreId != storeId)
            {
                return NotFound(new { message = "المستخدم غير موجود." });
            }

            if (!await _userManager.CheckPasswordAsync(owner, dto.Password))
            {
                return BadRequest(new { message = "كلمة المرور غير صحيحة." });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1. حذف عناصر المرتجعات ثم المرتجعات
                var storeSalesReturnIds = await _context.SalesReturns
                    .Where(sr => sr.StoreId == storeId)
                    .Select(sr => sr.Id)
                    .ToListAsync();

                if (storeSalesReturnIds.Count > 0)
                {
                    var salesReturnItems = await _context.SalesReturnItems
                        .Where(sri => storeSalesReturnIds.Contains(sri.SalesReturnId))
                        .ToListAsync();
                    _context.SalesReturnItems.RemoveRange(salesReturnItems);

                    var salesReturns = await _context.SalesReturns
                        .Where(sr => sr.StoreId == storeId)
                        .ToListAsync();
                    _context.SalesReturns.RemoveRange(salesReturns);
                }

                // 2. حذف دفعات العملاء
                var customerPayments = await _context.CustomerPayments
                    .Where(cp => cp.StoreId == storeId)
                    .ToListAsync();
                _context.CustomerPayments.RemoveRange(customerPayments);

                // 3. حذف عناصر الفواتير ثم الفواتير
                var storeInvoiceIds = await _context.Invoices
                    .Where(i => i.StoreId == storeId)
                    .Select(i => i.Id)
                    .ToListAsync();

                if (storeInvoiceIds.Count > 0)
                {
                    var invoiceItems = await _context.InvoiceItems
                        .Where(ii => storeInvoiceIds.Contains(ii.InvoiceId))
                        .ToListAsync();
                    _context.InvoiceItems.RemoveRange(invoiceItems);

                    var invoices = await _context.Invoices
                        .Where(i => i.StoreId == storeId)
                        .ToListAsync();
                    _context.Invoices.RemoveRange(invoices);
                }

                // 4. حذف العملاء
                var customers = await _context.Customers
                    .Where(c => c.StoreId == storeId)
                    .ToListAsync();
                _context.Customers.RemoveRange(customers);

                // 5. حذف عناصر المشتريات ثم المشتريات
                var storePurchaseIds = await _context.Purchases
                    .Where(p => p.StoreId == storeId)
                    .Select(p => p.Id)
                    .ToListAsync();

                if (storePurchaseIds.Count > 0)
                {
                    var purchaseItems = await _context.PurchaseItems
                        .Where(pi => storePurchaseIds.Contains(pi.PurchaseId))
                        .ToListAsync();
                    _context.PurchaseItems.RemoveRange(purchaseItems);

                    var purchases = await _context.Purchases
                        .Where(p => p.StoreId == storeId)
                        .ToListAsync();
                    _context.Purchases.RemoveRange(purchases);
                }

                // 6. حذف الورديات الخاصة بالمتجر قبل حذف المستخدمين والمتجر
                var cashShifts = await _context.CashShifts
                    .Where(cs => cs.StoreId == storeId)
                    .ToListAsync();
                _context.CashShifts.RemoveRange(cashShifts);

                // 7. حذف المصاريف والمنتجات والأقسام
                var expenses = await _context.Expenses
                    .Where(e => e.StoreId == storeId)
                    .ToListAsync();
                _context.Expenses.RemoveRange(expenses);

                var products = await _context.Products
                    .Where(p => p.StoreId == storeId)
                    .ToListAsync();
                _context.Products.RemoveRange(products);

                var categories = await _context.Categories
                    .Where(c => c.StoreId == storeId)
                    .ToListAsync();
                _context.Categories.RemoveRange(categories);

                // 4. حذف رموز OTP المرتبطة بمستخدمي المتجر
                var storeUsers = await _userManager.Users
                    .Where(u => u.StoreId == storeId)
                    .ToListAsync();

                var userEmails = storeUsers
                    .Where(u => !string.IsNullOrWhiteSpace(u.Email))
                    .Select(u => u.Email!.ToLower())
                    .Distinct()
                    .ToList();

                if (userEmails.Count > 0)
                {
                    var otpCodes = await _context.OtpCodes
                        .Where(o => userEmails.Contains(o.Email.ToLower()))
                        .ToListAsync();
                    _context.OtpCodes.RemoveRange(otpCodes);
                }

                await _context.SaveChangesAsync();

                // 5. حذف جميع مستخدمي المتجر (البائعين + صاحب المتجر)
                foreach (var storeUser in storeUsers)
                {
                    var deleteUserResult = await _userManager.DeleteAsync(storeUser);
                    if (!deleteUserResult.Succeeded)
                    {
                        await transaction.RollbackAsync();
                        return BadRequest(deleteUserResult.Errors);
                    }
                }

                // 6. حذف سجل المتجر نفسه
                var store = await _context.Stores.FindAsync(storeId);
                if (store != null)
                {
                    _context.Stores.Remove(store);
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();
                return Ok(new { message = "تم حذف الحساب وجميع بيانات المتجر نهائياً بنجاح." });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task<string> CreateOtpRecordAsync(string email, string purpose)
        {
            var previousOtps = await _context.OtpCodes
                .Where(o => o.Email == email && o.Purpose == purpose && !o.IsUsed)
                .ToListAsync();

            foreach (var old in previousOtps)
            {
                old.IsUsed = true;
            }

            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

            var otp = new OtpCode
            {
                Email = email,
                Code = code,
                Purpose = purpose,
                ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                IsUsed = false,
                Attempts = 0,
                CreatedAt = DateTime.UtcNow
            };

            _context.OtpCodes.Add(otp);
            await _context.SaveChangesAsync();

            return code;
        }

        private async Task<(string code, bool emailSent)> GenerateAndSendOtpAsync(string email, string purpose)
        {
            var code = await CreateOtpRecordAsync(email, purpose);
            var emailSent = await _emailService.SendOtpEmailAsync(email, code, purpose);
            return (code, emailSent);
        }

        private static string NormalizeCountryCode(string? rawCountryCode)
        {
            if (string.IsNullOrWhiteSpace(rawCountryCode))
                return "+967";

            var converted = ConvertArabicDigitsToLatin(rawCountryCode.Trim());
            var digits = Regex.Replace(converted, @"\D", string.Empty);
            if (string.IsNullOrEmpty(digits))
                return "+967";

            return "+" + digits.TrimStart('0');
        }

        private static bool TryValidateAndNormalizePhone(
            string rawPhone,
            string normalizedCountryCode,
            out string localPhone,
            out string errorMessage)
        {
            localPhone = string.Empty;
            errorMessage = string.Empty;

            var converted = ConvertArabicDigitsToLatin(rawPhone.Trim());
            var digits = Regex.Replace(converted, @"\D", string.Empty);

            // إزالة 00 أو رمز الدولة إذا لصقه المستخدم داخل حقل الرقم المحلي
            var countryDigits = normalizedCountryCode.TrimStart('+');
            if (digits.StartsWith("00" + countryDigits, StringComparison.Ordinal))
            {
                digits = digits[(2 + countryDigits.Length)..];
            }
            else if (digits.StartsWith(countryDigits, StringComparison.Ordinal) && digits.Length > 9)
            {
                digits = digits[countryDigits.Length..];
            }

            // إزالة الصفر البادئ
            digits = digits.TrimStart('0');

            if (normalizedCountryCode == "+967")
            {
                if (!Regex.IsMatch(digits, @"^7[01378]\d{7}$"))
                {
                    errorMessage = "رقم الجوال اليمني غير صحيح. يجب أن يتكون من 9 أرقام ويبدأ بـ 77 أو 78 أو 71 أو 73 أو 70.";
                    return false;
                }
            }
            else
            {
                if (!Regex.IsMatch(digits, @"^\d{8,12}$"))
                {
                    errorMessage = "رقم الجوال الدولي غير صحيح. يجب أن يتكون من 8 إلى 12 رقماً.";
                    return false;
                }
            }

            localPhone = digits;
            return true;
        }

        private static (string countryCode, string smsPhone) SplitStoredPhoneForSms(string storedPhone)
        {
            var cleaned = storedPhone.Trim();
            if (cleaned.StartsWith("+967", StringComparison.Ordinal))
            {
                return ("+967", cleaned[4..]);
            }

            // للأرقام الدولية: نُرسل الرقم الدولي الكامل في حقل phone
            var match = Regex.Match(cleaned, @"^(\+\d{1,3})");
            var code = match.Success ? match.Groups[1].Value : "+967";
            return (code, cleaned);
        }

        private static string ConvertArabicDigitsToLatin(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            var sb = new StringBuilder(input.Length);
            foreach (var ch in input)
            {
                if (ch is >= '٠' and <= '٩')
                    sb.Append((char)('0' + (ch - '٠')));
                else if (ch is >= '۰' and <= '۹')
                    sb.Append((char)('0' + (ch - '۰')));
                else
                    sb.Append(ch);
            }
            return sb.ToString();
        }

        private async Task<string?> ValidateOtpAsync(string email, string code, string purpose, bool markAsUsed)
        {
            var otp = await _context.OtpCodes
                .Where(o => o.Email == email && o.Purpose == purpose && !o.IsUsed)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            if (otp == null)
            {
                return "لا يوجد رمز تحقق نشط. يرجى طلب رمز جديد.";
            }

            if (otp.Attempts >= MaxOtpAttempts)
            {
                otp.IsUsed = true;
                await _context.SaveChangesAsync();
                return "تم تجاوز الحد الأقصى للمحاولات. يرجى طلب رمز جديد.";
            }

            if (otp.ExpiresAt < DateTime.UtcNow)
            {
                otp.IsUsed = true;
                await _context.SaveChangesAsync();
                return "انتهت صلاحية رمز التحقق. يرجى طلب رمز جديد.";
            }

            if (!string.Equals(otp.Code, code, StringComparison.Ordinal))
            {
                otp.Attempts += 1;
                if (otp.Attempts >= MaxOtpAttempts)
                {
                    otp.IsUsed = true;
                }
                await _context.SaveChangesAsync();
                return "رمز التحقق غير صحيح.";
            }

            if (markAsUsed)
            {
                otp.IsUsed = true;
                await _context.SaveChangesAsync();
            }

            return null;
        }

        private async Task<AuthResponsePayload> BuildAuthResponseAsync(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? "Cashier";
            var isOwner = string.Equals(role, "Owner", StringComparison.OrdinalIgnoreCase);
            var store = await _context.Stores.FindAsync(user.StoreId);

            var permissions = new StaffPermissionsDto
            {
                CanGiveDiscount = isOwner || user.CanGiveDiscount,
                CanSellOnCredit = isOwner || user.CanSellOnCredit,
                CanManageProducts = isOwner || user.CanManageProducts,
                CanViewCostAndProfit = isOwner || user.CanViewCostAndProfit,
                CanViewAllInvoices = isOwner || user.CanViewAllInvoices
            };

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id),
                new(ClaimTypes.NameIdentifier, user.Id),
                new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
                new(ClaimTypes.Email, user.Email ?? string.Empty),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new(ClaimTypes.Role, role),
                new("storeId", user.StoreId.ToString()),
                new("fullName", user.FullName ?? string.Empty)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var jwtToken = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: creds
            );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(jwtToken);

            return new AuthResponsePayload
            {
                token = tokenString,
                accessToken = tokenString,
                email = user.Email ?? string.Empty,
                fullName = user.FullName ?? string.Empty,
                role = role,
                storeId = user.StoreId,
                storeName = store?.Name ?? "متجري",
                currency = store?.Currency ?? "ر.ي",
                permissions = permissions
            };
        }

        private static string? NormalizePurpose(string? purpose)
        {
            if (string.Equals(purpose, PurposeVerifyAccount, StringComparison.OrdinalIgnoreCase))
                return PurposeVerifyAccount;
            if (string.Equals(purpose, PurposeResetPassword, StringComparison.OrdinalIgnoreCase))
                return PurposeResetPassword;
            return null;
        }

        private sealed class AuthResponsePayload
        {
            public string token { get; set; } = string.Empty;
            public string accessToken { get; set; } = string.Empty;
            public string email { get; set; } = string.Empty;
            public string fullName { get; set; } = string.Empty;
            public string role { get; set; } = string.Empty;
            public int storeId { get; set; }
            public string storeName { get; set; } = string.Empty;
            public string currency { get; set; } = string.Empty;
            public StaffPermissionsDto permissions { get; set; } = new();
        }
    }
}
