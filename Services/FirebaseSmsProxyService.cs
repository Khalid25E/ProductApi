using System.Net.Http.Json;
using System.Security.Cryptography;

namespace ProductsApi.Services
{
    public class FirebaseSmsProxyService : ISmsProxyService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;
        private readonly ILogger<FirebaseSmsProxyService> _logger;

        public FirebaseSmsProxyService(
            HttpClient httpClient,
            IConfiguration config,
            ILogger<FirebaseSmsProxyService> logger)
        {
            _httpClient = httpClient;
            _config = config;
            _logger = logger;
        }

        public bool IsEnabled
        {
            get
            {
                var enabledFlag = _config.GetValue<bool?>("SmsProxy:Enabled");
                if (enabledFlag == false)
                {
                    return false;
                }

                var dbUrl = _config["SmsProxy:DatabaseUrl"];
                var dbSecret = _config["SmsProxy:DatabaseSecret"];
                return !string.IsNullOrWhiteSpace(dbUrl) && !string.IsNullOrWhiteSpace(dbSecret);
            }
        }

        public async Task<bool> QueueOtpSmsAsync(
            string phone,
            string countryCode,
            string userName,
            string storeName,
            string otpCode)
        {
            if (!IsEnabled)
            {
                return false;
            }

            var databaseUrl = _config["SmsProxy:DatabaseUrl"]!.TrimEnd('/');
            var databaseSecret = _config["SmsProxy:DatabaseSecret"]!.Trim();
            var queuePath = _config["SmsProxy:QueuePath"];
            if (string.IsNullOrWhiteSpace(queuePath))
            {
                queuePath = "sms_queue";
            }
            queuePath = queuePath.Trim('/');

            var safeUserName = string.IsNullOrWhiteSpace(userName) ? "عميلنا العزيز" : userName.Trim();
            var safeStoreName = string.IsNullOrWhiteSpace(storeName) ? "متجرك" : storeName.Trim();
            var variedMessage = BuildVariedOtpMessage(safeUserName, safeStoreName, otpCode);

            var payload = new
            {
                phone,
                countryCode,
                message = variedMessage,
                status = "pending",
                purpose = "Register",
                createdAtUtc = DateTime.UtcNow.ToString("O")
            };

            var requestUrl = $"{databaseUrl}/{queuePath}.json?auth={Uri.EscapeDataString(databaseSecret)}";

            try
            {
                using var response = await _httpClient.PostAsJsonAsync(requestUrl, payload);
                if (!response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning(
                        "Firebase SMS Proxy returned status {StatusCode}: {Body}",
                        (int)response.StatusCode, body);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to queue OTP SMS via Firebase SMS Proxy for {CountryCode}{Phone}", countryCode, phone);
                return false;
            }
        }

        private static string BuildVariedOtpMessage(string userName, string storeName, string otpCode)
        {
            // 8 صيغ عربية طبيعية ومتنوعة لمنع حظر الشريحة بسبب تكرار نفس النص
            var templates = new[]
            {
                $"مرحباً {userName}، رمز تفعيل حسابك في كاشيرك هو {otpCode} (صالح 10 دقائق).",
                $"أهلاً بك في {storeName} عبر كاشيرك — كود التأكيد الخاص بك: {otpCode}.",
                $"حياك الله {userName}، لتفعيل حساب متجر {storeName} أدخل الرمز {otpCode}.",
                $"كاشيرك: رمز التحقق الخاص بتسجيلك هو {otpCode}، لا تشاركه مع أحد.",
                $"عزيزي {userName}، استخدم الكود {otpCode} لإكمال تفعيل حسابك في تطبيق كاشيرك.",
                $"تم إنشاء حساب {storeName} بنجاح. أدخل رقم التأكيد {otpCode} للبدء الآن.",
                $"رمز الدخول والتأكيد لتطبيق كاشيرك هو {otpCode} — ينتهي خلال 10 دقائق.",
                $"أهلاً {userName} في نظام كاشيرك لإدارة {storeName}، كود التفعيل: {otpCode}."
            };

            var index = RandomNumberGenerator.GetInt32(0, templates.Length);
            return templates[index];
        }
    }
}
