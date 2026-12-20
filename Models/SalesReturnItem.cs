using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class SalesReturnItem
    {
        public int Id { get; set; }

        public int SalesReturnId { get; set; }

        public SalesReturn? SalesReturn { get; set; }

        public int InvoiceItemId { get; set; }

        public InvoiceItem? InvoiceItem { get; set; }

        public int? ProductId { get; set; }

        public Product? Product { get; set; }

        [Required]
        public string ProductName { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal UnitCostPrice { get; set; }

        public decimal LineRefundTotal { get; set; }
    }
}
