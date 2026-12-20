using System.ComponentModel.DataAnnotations;

namespace ProductsApi.DTOs
{
    public class CustomerUpsertDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        public string? Phone { get; set; }

        public string? Notes { get; set; }
    }

    public class CustomerSummaryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public decimal TotalCredit { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal RemainingDebt { get; set; }
        public int UnpaidInvoicesCount { get; set; }
        public DateTime? LastTransactionAt { get; set; }
    }

    public class CreateCustomerPaymentDto
    {
        public int? InvoiceId { get; set; }

        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        public string? Notes { get; set; }
    }

    public class CustomerPaymentResponseDto
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public int? InvoiceId { get; set; }
        public decimal Amount { get; set; }
        public string? Notes { get; set; }
        public string? ReceivedByUserId { get; set; }
        public DateTime PaidAt { get; set; }
    }

    public class CustomerStatementDto
    {
        public CustomerSummaryDto Customer { get; set; } = new();
        public List<InvoiceResponseDto> CreditInvoices { get; set; } = new();
        public List<CustomerPaymentResponseDto> Payments { get; set; } = new();
    }
}
