using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class Store
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = "متجري";

        [Required]
        public string Currency { get; set; } = "ر.ي";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
