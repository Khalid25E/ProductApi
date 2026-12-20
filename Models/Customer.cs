using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class Customer
    {
        public int Id { get; set; }

        public int StoreId { get; set; }

        public Store? Store { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string? Phone { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
