using System.ComponentModel.DataAnnotations;

namespace ProductsApi.DTOs
{
    public class OpenShiftDto
    {
        [Range(0, double.MaxValue)]
        public decimal OpeningBalance { get; set; } = 0;

        public string? Notes { get; set; }
    }

    public class CloseShiftDto
    {
        [Range(0, double.MaxValue)]
        public decimal ActualCash { get; set; }

        public string? Notes { get; set; }
    }

    public class CashShiftResponseDto
    {
        public int Id { get; set; }
        public int StoreId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public DateTime OpenedAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public bool IsOpen { get; set; }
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
