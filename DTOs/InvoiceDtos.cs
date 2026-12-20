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

        public int? CustomerId { get; set; }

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
        public int ReturnedQuantity { get; set; }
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
        public int? CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal ReturnedAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public string ReturnStatus { get; set; } = "None"; // "None" | "Partial" | "Full"
        public bool IsPaid { get; set; }
        public DateTime? PaidAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<InvoiceItemResponseDto> Items { get; set; } = new();
    }

    public class CreateSalesReturnItemDto
    {
        [Required]
        public int InvoiceItemId { get; set; }

        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }
    }

    public class CreateSalesReturnDto
    {
        public string? Reason { get; set; }

        [Required, MinLength(1)]
        public List<CreateSalesReturnItemDto> Items { get; set; } = new();
    }

    public class SalesReturnItemResponseDto
    {
        public int Id { get; set; }
        public int InvoiceItemId { get; set; }
        public int? ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal UnitCostPrice { get; set; }
        public decimal LineRefundTotal { get; set; }
    }

    public class SalesReturnResponseDto
    {
        public int Id { get; set; }
        public int InvoiceId { get; set; }
        public string ProcessedByUserId { get; set; } = string.Empty;
        public string? Reason { get; set; }
        public decimal TotalRefundAmount { get; set; }
        public decimal TotalProfitImpact { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<SalesReturnItemResponseDto> Items { get; set; } = new();
        public InvoiceResponseDto? Invoice { get; set; }
    }
}
