using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class CashShift
    {
        public int Id { get; set; }

        public int StoreId { get; set; }

        public Store? Store { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public ApplicationUser? User { get; set; }

        [Required]
        public string UserName { get; set; } = string.Empty;

        public DateTime OpenedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ClosedAt { get; set; }

        public bool IsOpen { get; set; } = true;

        public decimal OpeningBalance { get; set; }

        public decimal CashSalesTotal { get; set; }

        public decimal CreditSalesTotal { get; set; }

        public decimal CashRefundsTotal { get; set; }

        public decimal CustomerPaymentsTotal { get; set; }

        public decimal ExpensesTotal { get; set; }

        public decimal ExpectedCash { get; set; }

        public decimal? ActualCash { get; set; }

        public decimal? Difference { get; set; }

        public string? Notes { get; set; }
    }
}
