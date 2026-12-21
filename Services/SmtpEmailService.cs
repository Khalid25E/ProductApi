using System.Net;
using System.Net.Mail;

namespace ProductsApi.Services
{
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task<bool> SendOtpEmailAsync(string toEmail, string code, string purpose)
        {
            var host = _config["Smtp:Host"] ?? "smtp.gmail.com";
            var portValue = _config["Smtp:Port"];
            var port = int.TryParse(portValue, out var parsedPort) ? parsedPort : 587;
            var username = _config["Smtp:Username"];
            var password = _config["Smtp:Password"];
            var fromName = _config["Smtp:FromName"] ?? "كاشيرك - Cashierak";
            var fromEmail = _config["Smtp:FromEmail"];

            // وضع التجربة بدون إعداد SMTP
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogInformation(
                    "[DEV OTP] SMTP is not configured. Email: {Email}, Purpose: {Purpose}, Code: {Code}",
                    toEmail, purpose, code);
                return false;
            }

            if (string.IsNullOrWhiteSpace(fromEmail))
            {
                fromEmail = username;
            }

            var isReset = string.Equals(purpose, "ResetPassword", StringComparison.OrdinalIgnoreCase);
            var subject = isReset
                ? "إعادة تعيين كلمة المرور — كاشيرك"
                : "تأكيد حسابك الجديد — كاشيرك";

            var badgeText = isReset
                ? "استعادة الحساب"
                : "تأكيد الحساب الجديد";

            var title = isReset
                ? "إعادة تعيين كلمة المرور"
                : "أهلاً بك في كاشيرك!";

            var bodyText = isReset
                ? "تلقّينا طلباً لإعادة تعيين كلمة المرور الخاصة بحسابك في <strong>كاشيرك</strong>. أدخل رمز التحقق التالي في التطبيق لاستعادة الدخول إلى حسابك بأمان:"
                : "يسعدنا انضمامك إلى <strong>كاشيرك</strong> لإدارة مبيعات ومخزون متجرك بسهولة. أدخل رمز التحقق التالي في التطبيق لتفعيل حسابك والبدء فوراً:";

            var htmlBody = $@"
<!DOCTYPE html>
<html lang=""ar"" dir=""rtl"">
<head>
  <meta charset=""utf-8"" />
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
  <title>{subject}</title>
</head>
<body style=""margin:0;padding:0;background-color:#F4F6FA;font-family:'Segoe UI',Tahoma,Arial,sans-serif;direction:rtl;-webkit-font-smoothing:antialiased;"">
  <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""background-color:#F4F6FA;padding:32px 16px;"">
    <tr>
      <td align=""center"">
        <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"" style=""max-width:520px;background-color:#FFFFFF;border-radius:16px;overflow:hidden;border:1px solid #E5E7EB;box-shadow:0 6px 24px rgba(15,23,42,0.06);"">
          <!-- الترويسة -->
          <tr>
            <td style=""background-color:#1E40AF;padding:28px 24px;text-align:center;"">
              <h1 style=""margin:0;color:#FFFFFF;font-size:24px;font-weight:700;letter-spacing:0.3px;"">كاشيرك — Cashierak</h1>
              <p style=""margin:8px 0 0;color:#DBEAFE;font-size:13px;font-weight:400;"">نظام إدارة المبيعات والمخزون والحسابات</p>
            </td>
          </tr>

          <!-- المحتوى -->
          <tr>
            <td style=""padding:32px 28px 28px;text-align:center;color:#1F2937;"">
              <span style=""display:inline-block;padding:5px 14px;background-color:#EFF6FF;color:#1E40AF;border-radius:999px;font-size:12px;font-weight:600;margin-bottom:14px;"">{badgeText}</span>
              <h2 style=""margin:0 0 12px;font-size:20px;font-weight:700;color:#111827;"">{title}</h2>
              <p style=""margin:0 0 26px;font-size:14px;line-height:1.8;color:#4B5563;"">{bodyText}</p>

              <!-- مربع رمز التحقق -->
              <table role=""presentation"" cellspacing=""0"" cellpadding=""0"" border=""0"" align=""center"" style=""margin:0 auto 22px;"">
                <tr>
                  <td style=""background-color:#F8FAFC;border:2px dashed #1E40AF;border-radius:12px;padding:16px 32px;text-align:center;"">
                    <span style=""display:inline-block;font-family:'Courier New',Consolas,monospace;font-size:34px;font-weight:700;letter-spacing:10px;color:#1E40AF;direction:ltr;unicode-bidi:bidi-override;padding-left:10px;"">{code}</span>
                  </td>
                </tr>
              </table>

              <!-- مدة الصلاحية -->
              <p style=""margin:0 0 18px;font-size:13px;color:#374151;"">
                هذا الرمز صالح لمدة <strong style=""color:#1E40AF;"">10 دقائق</strong> فقط.
              </p>

              <!-- تنبيه الأمان -->
              <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" border=""0"">
                <tr>
                  <td style=""background-color:#F9FAFB;border:1px solid #E5E7EB;border-radius:10px;padding:14px 16px;text-align:center;"">
                    <p style=""margin:0;font-size:12.5px;line-height:1.7;color:#6B7280;"">
                      إذا لم تطلب هذا الرمز، يمكنك تجاهل هذه الرسالة بأمان ولن يتغير أي شيء في حسابك.
                    </p>
                  </td>
                </tr>
              </table>
            </td>
          </tr>

          <!-- التذييل -->
          <tr>
            <td style=""background-color:#F8FAFC;padding:18px 24px;text-align:center;border-top:1px solid #E5E7EB;"">
              <p style=""margin:0;font-size:13px;font-weight:600;color:#1E40AF;"">كاشيرك</p>
              <p style=""margin:4px 0 0;font-size:11.5px;color:#9CA3AF;"">© {DateTime.UtcNow.Year} كاشيرك (Cashierak). جميع الحقوق محفوظة.</p>
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>";

            using var message = new MailMessage
            {
                From = new MailAddress(fromEmail, fromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(toEmail);

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = true,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(username, password)
            };

            await client.SendMailAsync(message);
            return true;
        }
    }
}
