namespace ProductsApi.DTOs
{
    public class LowStockProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int StockQuantity { get; set; }
        public int MinStockAlert { get; set; }
        public string? Barcode { get; set; }
    }

    public class ExpiringSoonProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int StockQuantity { get; set; }
        public DateTime ExpiryDate { get; set; }
        public bool IsExpired { get; set; }
        public int DaysUntilExpiry { get; set; }
        public string? Barcode { get; set; }
    }

    public class DailySalesDto
    {
        public string Date { get; set; } = string.Empty;
        public decimal Sales { get; set; }
        public decimal Profit { get; set; }
        public int InvoicesCount { get; set; }
    }

    public class TopSellingProductDto
    {
        public int? ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int TotalQuantity { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class DashboardSummaryDto
    {
        public decimal TodaySales { get; set; }
        public decimal TodayProfit { get; set; }
        public decimal TodayExpenses { get; set; }
        public decimal TodayNetProfit { get; set; }
        public int TodayInvoicesCount { get; set; }
        public int TotalProductsCount { get; set; }
        public int LowStockCount { get; set; }
        public int ExpiringSoonCount { get; set; }
        public decimal TotalUnpaidDebts { get; set; }
        public int UnpaidDebtsCount { get; set; }
        public decimal MonthPurchasesTotal { get; set; }
        public decimal MonthExpensesTotal { get; set; }
        public List<LowStockProductDto> LowStockProducts { get; set; } = new();
        public List<ExpiringSoonProductDto> ExpiringSoonProducts { get; set; } = new();
        public List<DailySalesDto> Last7DaysSales { get; set; } = new();
        public List<TopSellingProductDto> TopSellingProducts { get; set; } = new();
    }
}
