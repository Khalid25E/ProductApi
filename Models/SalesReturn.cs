using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class SalesReturn
    {
        public int Id { get; set; }

        public int StoreId { get; set; }

        public Store? Store { get; set; }

        public int InvoiceId { get; set; }

        public Invoice? Invoice { get; set; }

        [Required]
        public string ProcessedByUserId { get; set; } = string.Empty;

        public string? Reason { get; set; }

        public decimal TotalRefundAmount { get; set; }

        public decimal TotalProfitImpact { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public List<SalesReturnItem> Items { get; set; } = new();
    }
}
