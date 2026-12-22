namespace ProductsApi.Services
{
    public interface ISmsProxyService
    {
        bool IsEnabled { get; }

        /// <summary>
        /// يضيف رسالة OTP إلى طابور Firebase Realtime Database ليقوم تطبيق الأندرويد بإرسالها عبر الشريحة.
        /// يُرجع true عند نجاح الإرسال إلى Firebase و false عند الفشل (لتفعيل الـ Fallback إلى البريد الإلكتروني).
        /// </summary>
        Task<bool> QueueOtpSmsAsync(
            string phone,
            string countryCode,
            string userName,
            string storeName,
            string otpCode);
    }
}
