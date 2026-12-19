using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class Purchase
    {
        public int Id { get; set; }

        [Required]
        public string PurchaseNumber { get; set; } = string.Empty;

        public int StoreId { get; set; }

        public Store? Store { get; set; }

        [Required]
        public string SupplierName { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public List<PurchaseItem> Items { get; set; } = new();
    }
}
