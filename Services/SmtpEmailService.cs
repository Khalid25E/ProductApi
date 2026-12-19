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
                ? "إعادة تعيين كلمة المرور - كاشيرك"
                : "تأكيد حسابك - كاشيرك";

            var title = isReset
                ? "طلب إعادة تعيين كلمة المرور"
                : "مرحباً بك في كاشيرك";

            var bodyText = isReset
                ? "استخدم الرمز التالي لإعادة تعيين كلمة المرور الخاصة بحسابك:"
                : "شكراً لتسجيلك في نظام كاشيرك. استخدم الرمز التالي لتأكيد بريدك الإلكتروني:";

            var htmlBody = $@"
<!DOCTYPE html>
<html lang=""ar"" dir=""rtl"">
<head>
  <meta charset=""utf-8"" />
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
</head>
<body style=""margin:0;padding:0;background-color:#f4f6f9;font-family:'Segoe UI',Tahoma,Arial,sans-serif;direction:rtl;"">
  <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""padding:32px 16px;"">
    <tr>
      <td align=""center"">
        <table role=""presentation"" width=""100%"" style=""max-width:480px;background:#ffffff;border-radius:14px;overflow:hidden;box-shadow:0 4px 16px rgba(0,0,0,0.06);"">
          <tr>
            <td style=""background:#1e3a8a;padding:24px;text-align:center;"">
              <h1 style=""margin:0;color:#ffffff;font-size:22px;font-weight:700;"">كاشيرك - Cashierak</h1>
            </td>
          </tr>
          <tr>
            <td style=""padding:32px 28px;text-align:center;color:#1f2937;"">
              <h2 style=""margin:0 0 12px;font-size:18px;color:#111827;"">{title}</h2>
              <p style=""margin:0 0 24px;font-size:14px;line-height:1.7;color:#4b5563;"">{bodyText}</p>
              <div style=""display:inline-block;padding:14px 28px;background:#eff6ff;border:2px dashed #2563eb;border-radius:10px;font-size:30px;font-weight:700;letter-spacing:8px;color:#1e3a8a;direction:ltr;"">
                {code}
              </div>
              <p style=""margin:24px 0 0;font-size:13px;color:#6b7280;"">
                هذا الرمز صالح لمدة <strong>10 دقائق</strong> فقط. إذا لم تطلب هذا الإجراء، يمكنك تجاهل هذه الرسالة.
              </p>
            </td>
          </tr>
          <tr>
            <td style=""background:#f9fafb;padding:16px;text-align:center;font-size:12px;color:#9ca3af;border-top:1px solid #e5e7eb;"">
              © {DateTime.UtcNow.Year} كاشيرك (Cashierak). جميع الحقوق محفوظة.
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
