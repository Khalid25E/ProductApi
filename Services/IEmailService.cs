namespace ProductsApi.Services
{
    public interface IEmailService
    {
        /// <summary>
        /// يرسل رمز التحقق OTP عبر البريد الإلكتروني.
        /// يُرجع true إذا تم الإرسال الفعلي عبر SMTP، و false إذا كان النظام في وضع التجربة بدون SMTP.
        /// </summary>
        Task<bool> SendOtpEmailAsync(string toEmail, string code, string purpose);
    }
}
