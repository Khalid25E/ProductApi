using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class InvoiceItem
    {
        public int Id { get; set; }

        public int InvoiceId { get; set; }

        public Invoice? Invoice { get; set; }

        public int? ProductId { get; set; }

        public Product? Product { get; set; }

        [Required]
        public string ProductName { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public int ReturnedQuantity { get; set; } = 0;

        public decimal UnitPrice { get; set; }

        public decimal UnitCostPrice { get; set; }

        public decimal LineTotal { get; set; }
    }
}
