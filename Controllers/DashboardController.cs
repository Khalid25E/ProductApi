using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductsApi.Data;
using ProductsApi.DTOs;
using ProductsApi.Extensions;

namespace ProductsApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Owner")]
    public class DashboardController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Dashboard/summary
        [HttpGet("summary")]
        public async Task<ActionResult<DashboardSummaryDto>> GetSummary()
        {
            var storeId = User.GetStoreId();
            var todayStart = DateTime.UtcNow.Date;
            var tomorrowStart = todayStart.AddDays(1);
            var sevenDaysStart = todayStart.AddDays(-6);
            var monthStart = new DateTime(todayStart.Year, todayStart.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var nextMonthStart = monthStart.AddMonths(1);

            // مبيعات اليوم
            var todayInvoices = await _context.Invoices
                .Where(i => i.StoreId == storeId && i.CreatedAt >= todayStart && i.CreatedAt < tomorrowStart)
                .Select(i => new { i.Total, i.TotalProfit })
                .ToListAsync();

            // مرتجعات اليوم (تُخصم من مبيعات وأرباح اليوم لدقة صافي الربح)
            var todayReturns = await _context.SalesReturns
                .Where(sr => sr.StoreId == storeId && sr.CreatedAt >= todayStart && sr.CreatedAt < tomorrowStart)
                .Select(sr => new { sr.TotalRefundAmount, sr.TotalProfitImpact })
                .ToListAsync();

            var todaySales = todayInvoices.Sum(i => i.Total) - todayReturns.Sum(r => r.TotalRefundAmount);
            var todayProfit = todayInvoices.Sum(i => i.TotalProfit) - todayReturns.Sum(r => r.TotalProfitImpact);
            var todayInvoicesCount = todayInvoices.Count;

            // مصاريف اليوم وصافي الربح الحقيقي
            var todayExpenses = await _context.Expenses
                .Where(e => e.StoreId == storeId && e.ExpenseDate >= todayStart && e.ExpenseDate < tomorrowStart)
                .SumAsync(e => (decimal?)e.Amount) ?? 0m;

            var todayNetProfit = todayProfit - todayExpenses;

            // الديون غير المسددة (المتبقي الفعلي: Total - ReturnedAmount - PaidAmount)
            var unpaidDebts = await _context.Invoices
                .Where(i => i.StoreId == storeId && i.PaymentMethod == "Credit" && !i.IsPaid)
                .Select(i => new { i.Total, i.ReturnedAmount, i.PaidAmount })
                .ToListAsync();

            var totalUnpaidDebts = unpaidDebts.Sum(i => Math.Max(0m, i.Total - i.ReturnedAmount - i.PaidAmount));
            var unpaidDebtsCount = unpaidDebts.Count;

            // مشتريات ومصاريف الشهر الحالي
            var monthPurchasesTotal = await _context.Purchases
                .Where(p => p.StoreId == storeId && p.CreatedAt >= monthStart && p.CreatedAt < nextMonthStart)
                .SumAsync(p => (decimal?)p.TotalAmount) ?? 0m;

            var monthExpensesTotal = await _context.Expenses
                .Where(e => e.StoreId == storeId && e.ExpenseDate >= monthStart && e.ExpenseDate < nextMonthStart)
                .SumAsync(e => (decimal?)e.Amount) ?? 0m;

            // المنتجات والمخزون المنخفض
            var totalProductsCount = await _context.Products
                .CountAsync(p => p.StoreId == storeId);

            var lowStockProducts = await _context.Products
                .Where(p => p.StoreId == storeId && p.StockQuantity <= p.MinStockAlert)
                .OrderBy(p => p.StockQuantity)
                .Select(p => new LowStockProductDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    StockQuantity = p.StockQuantity,
                    MinStockAlert = p.MinStockAlert,
                    Barcode = p.Barcode
                })
                .ToListAsync();

            var lowStockCount = lowStockProducts.Count;

            // المنتجات المنتهية أو التي تنتهي صلاحيتها خلال 30 يوماً (بكمية > 0)
            var expiryCutoff = todayStart.AddDays(30);
            var expiringRaw = await _context.Products
                .Where(p => p.StoreId == storeId
                    && p.StockQuantity > 0
                    && p.ExpiryDate != null
                    && p.ExpiryDate <= expiryCutoff)
                .OrderBy(p => p.ExpiryDate)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.StockQuantity,
                    ExpiryDate = p.ExpiryDate!.Value,
                    p.Barcode
                })
                .ToListAsync();

            var expiringSoonProducts = expiringRaw
                .Select(p => new ExpiringSoonProductDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    StockQuantity = p.StockQuantity,
                    ExpiryDate = p.ExpiryDate,
                    IsExpired = p.ExpiryDate.Date < todayStart,
                    DaysUntilExpiry = (int)(p.ExpiryDate.Date - todayStart).TotalDays,
                    Barcode = p.Barcode
                })
                .ToList();

            var expiringSoonCount = expiringSoonProducts.Count;

            // مبيعات آخر 7 أيام
            var recentInvoices = await _context.Invoices
                .Where(i => i.StoreId == storeId && i.CreatedAt >= sevenDaysStart && i.CreatedAt < tomorrowStart)
                .Select(i => new { Date = i.CreatedAt.Date, i.Total, i.TotalProfit })
                .ToListAsync();

            var groupedByDay = recentInvoices
                .GroupBy(i => i.Date)
                .ToDictionary(g => g.Key, g => g.ToList());

            var last7DaysSales = Enumerable.Range(0, 7)
                .Select(offset =>
                {
                    var date = sevenDaysStart.AddDays(offset);
                    groupedByDay.TryGetValue(date, out var list);
                    return new DailySalesDto
                    {
                        Date = date.ToString("yyyy-MM-dd"),
                        Sales = list?.Sum(x => x.Total) ?? 0,
                        Profit = list?.Sum(x => x.TotalProfit) ?? 0,
                        InvoicesCount = list?.Count ?? 0
                    };
                })
                .ToList();

            // الأكثر مبيعاً (أعلى 5 منتجات في المتجر)
            var topSellingProducts = await _context.InvoiceItems
                .Where(ii => ii.Invoice != null && ii.Invoice.StoreId == storeId)
                .GroupBy(ii => new { ii.ProductId, ii.ProductName })
                .Select(g => new TopSellingProductDto
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.ProductName,
                    TotalQuantity = g.Sum(x => x.Quantity),
                    TotalRevenue = g.Sum(x => x.LineTotal)
                })
                .OrderByDescending(x => x.TotalQuantity)
                .Take(5)
                .ToListAsync();

            return Ok(new DashboardSummaryDto
            {
                TodaySales = todaySales,
                TodayProfit = todayProfit,
                TodayExpenses = todayExpenses,
                TodayNetProfit = todayNetProfit,
                TodayInvoicesCount = todayInvoicesCount,
                TotalProductsCount = totalProductsCount,
                LowStockCount = lowStockCount,
                ExpiringSoonCount = expiringSoonCount,
                TotalUnpaidDebts = totalUnpaidDebts,
                UnpaidDebtsCount = unpaidDebtsCount,
                MonthPurchasesTotal = monthPurchasesTotal,
                MonthExpensesTotal = monthExpensesTotal,
                LowStockProducts = lowStockProducts,
                ExpiringSoonProducts = expiringSoonProducts,
                Last7DaysSales = last7DaysSales,
                TopSellingProducts = topSellingProducts
            });
        }
    }
}
