using System.ComponentModel.DataAnnotations;

namespace ProductsApi.DTOs
{
    public class CreateInvoiceItemDto
    {
        public int? ProductId { get; set; }

        [Required]
        public string ProductName { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Range(0, double.MaxValue)]
        public decimal UnitPrice { get; set; }
    }

    public class CreateInvoiceDto
    {
        public string? ClientInvoiceId { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Discount { get; set; } = 0;

        [Required]
        public string PaymentMethod { get; set; } = "Cash"; // "Cash" or "Credit"

        public string? CustomerName { get; set; }

        [Required, MinLength(1)]
        public List<CreateInvoiceItemDto> Items { get; set; } = new();
    }

    public class InvoiceItemResponseDto
    {
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal? UnitCostPrice { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class InvoiceResponseDto
    {
        public int Id { get; set; }
        public string? ClientInvoiceId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public int StoreId { get; set; }
        public string CashierId { get; set; } = string.Empty;
        public string CashierName { get; set; } = string.Empty;
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
        public decimal? TotalProfit { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public bool IsPaid { get; set; }
        public DateTime? PaidAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<InvoiceItemResponseDto> Items { get; set; } = new();
    }
}
