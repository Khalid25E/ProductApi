using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ProductsApi.Data;
using ProductsApi.DTOs;
using ProductsApi.Models;
using ProductsApi.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace ProductsApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private const string PurposeVerifyAccount = "VerifyAccount";
        private const string PurposeResetPassword = "ResetPassword";
        private const int MaxOtpAttempts = 5;

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _config;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            AppDbContext context,
            IEmailService emailService,
            IConfiguration config)
        {
            _userManager = userManager;
            _context = context;
            _emailService = emailService;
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
                FullName = dto.FullName?.Trim() ?? string.Empty,
                StoreId = store.Id,
                IsActive = true,
                IsEmailVerified = false,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
            {
                _context.Stores.Remove(store);
                await _context.SaveChangesAsync();
                return BadRequest(result.Errors);
            }

            await _userManager.AddToRoleAsync(user, "Owner");

            var (code, emailSent) = await GenerateAndSendOtpAsync(normalizedEmail, PurposeVerifyAccount);

            if (!emailSent)
            {
                return Ok(new
                {
                    message = "تم إنشاء الحساب. تم تسجيل رمز التحقق في السجل لوضع التجربة.",
                    requiresVerification = true,
                    email = normalizedEmail,
                    devOtp = code
                });
            }

            return Ok(new
            {
                message = "تم إنشاء الحساب بنجاح. يرجى التحقق من بريدك الإلكتروني لإدخال رمز التأكيد.",
                requiresVerification = true,
                email = normalizedEmail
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
                session.currency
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

            var (code, emailSent) = await GenerateAndSendOtpAsync(normalizedEmail, purpose);

            if (!emailSent)
            {
                return Ok(new
                {
                    message = "تم إنشاء رمز تحقق جديد (وضع التجربة بدون SMTP).",
                    email = normalizedEmail,
                    devOtp = code
                });
            }

            return Ok(new
            {
                message = "تم إرسال رمز تحقق جديد إلى بريدك الإلكتروني.",
                email = normalizedEmail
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

        private async Task<(string code, bool emailSent)> GenerateAndSendOtpAsync(string email, string purpose)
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

            var emailSent = await _emailService.SendOtpEmailAsync(email, code, purpose);
            return (code, emailSent);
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
            var store = await _context.Stores.FindAsync(user.StoreId);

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
                currency = store?.Currency ?? "ر.ي"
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
        }
    }
}
