using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class OtpCode
    {
        public int Id { get; set; }

        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Code { get; set; } = string.Empty;

        [Required]
        public string Purpose { get; set; } = string.Empty; // "VerifyAccount" or "ResetPassword"

        public DateTime ExpiresAt { get; set; }

        public bool IsUsed { get; set; } = false;

        public int Attempts { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
