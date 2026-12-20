using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class Invoice
    {
        public int Id { get; set; }

        public string? ClientInvoiceId { get; set; }

        [Required]
        public string InvoiceNumber { get; set; } = string.Empty;

        public int StoreId { get; set; }

        public Store? Store { get; set; }

        [Required]
        public string CashierId { get; set; } = string.Empty;

        [Required]
        public string CashierName { get; set; } = string.Empty;

        public decimal Subtotal { get; set; }

        public decimal Discount { get; set; }

        public decimal Total { get; set; }

        public decimal TotalProfit { get; set; }

        [Required]
        public string PaymentMethod { get; set; } = "Cash"; // "Cash" or "Credit"

        public int? CustomerId { get; set; }

        public Customer? Customer { get; set; }

        public string? CustomerName { get; set; }

        public decimal PaidAmount { get; set; } = 0;

        public decimal ReturnedAmount { get; set; } = 0;

        public bool IsPaid { get; set; } = true;

        public DateTime? PaidAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public List<InvoiceItem> Items { get; set; } = new();
    }
}
