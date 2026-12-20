using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductsApi.Data;
using ProductsApi.DTOs;
using ProductsApi.Extensions;
using ProductsApi.Models;

namespace ProductsApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ShiftsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ShiftsController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // POST: api/Shifts/open
        [HttpPost("open")]
        public async Task<ActionResult<CashShiftResponseDto>> OpenShift(OpenShiftDto dto)
        {
            if (dto.OpeningBalance < 0m)
            {
                return BadRequest(new { message = "الرصيد الافتتاحي يجب أن يكون صفراً أو أكبر." });
            }

            var storeId = User.GetStoreId();
            var userId = User.GetUserId();
            var userName = User.GetFullName();

            var hasOpenShift = await _context.CashShifts
                .AnyAsync(s => s.StoreId == storeId && s.UserId == userId && s.IsOpen);

            if (hasOpenShift)
            {
                return BadRequest(new { message = "لديك وردية مفتوحة بالفعل. يرجى إقفالها أولاً قبل فتح وردية جديدة." });
            }

            var shift = new CashShift
            {
                StoreId = storeId,
                UserId = userId,
                UserName = userName,
                OpenedAt = DateTime.UtcNow,
                IsOpen = true,
                OpeningBalance = dto.OpeningBalance,
                ExpectedCash = dto.OpeningBalance,
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
            };

            _context.CashShifts.Add(shift);
            await _context.SaveChangesAsync();

            return Ok(MapToDto(shift));
        }

        // GET: api/Shifts/current
        [HttpGet("current")]
        public async Task<ActionResult<CashShiftResponseDto>> GetCurrentShift()
        {
            var storeId = User.GetStoreId();
            var userId = User.GetUserId();
            var isOwner = User.IsOwner();

            var shift = await _context.CashShifts
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.StoreId == storeId && s.UserId == userId && s.IsOpen);

            if (shift == null)
            {
                return NoContent();
            }

            var live = await CalculateTotalsAsync(shift, DateTime.UtcNow, isOwner);
            return Ok(new CashShiftResponseDto
            {
                Id = shift.Id,
                StoreId = shift.StoreId,
                UserId = shift.UserId,
                UserName = shift.UserName,
                OpenedAt = shift.OpenedAt,
                ClosedAt = shift.ClosedAt,
                IsOpen = shift.IsOpen,
                OpeningBalance = shift.OpeningBalance,
                CashSalesTotal = live.CashSalesTotal,
                CreditSalesTotal = live.CreditSalesTotal,
                CashRefundsTotal = live.CashRefundsTotal,
                CustomerPaymentsTotal = live.CustomerPaymentsTotal,
                ExpensesTotal = live.ExpensesTotal,
                ExpectedCash = live.ExpectedCash,
                ActualCash = shift.ActualCash,
                Difference = shift.Difference,
                Notes = shift.Notes
            });
        }

        // POST: api/Shifts/5/close
        [HttpPost("{id:int}/close")]
        public async Task<ActionResult<CashShiftResponseDto>> CloseShift(int id, CloseShiftDto dto)
        {
            if (dto.ActualCash < 0m)
            {
                return BadRequest(new { message = "المبلغ الفعلي في الصندوق يجب أن يكون صفراً أو أكبر." });
            }

            var storeId = User.GetStoreId();
            var currentUserId = User.GetUserId();
            var isCurrentUserOwner = User.IsOwner();

            var shift = await _context.CashShifts
                .FirstOrDefaultAsync(s => s.Id == id && s.StoreId == storeId);

            if (shift == null)
            {
                return NotFound(new { message = "الوردية غير موجودة." });
            }

            if (shift.UserId != currentUserId && !isCurrentUserOwner)
            {
                return Forbid();
            }

            if (!shift.IsOpen)
            {
                return BadRequest(new { message = "هذه الوردية مغلقة بالفعل." });
            }

            bool isShiftUserOwner;
            if (shift.UserId == currentUserId)
            {
                isShiftUserOwner = isCurrentUserOwner;
            }
            else
            {
                var shiftUser = await _userManager.FindByIdAsync(shift.UserId);
                isShiftUserOwner = shiftUser != null && await _userManager.IsInRoleAsync(shiftUser, "Owner");
            }

            var closedAt = DateTime.UtcNow;
            var totals = await CalculateTotalsAsync(shift, closedAt, isShiftUserOwner);

            shift.CashSalesTotal = totals.CashSalesTotal;
            shift.CreditSalesTotal = totals.CreditSalesTotal;
            shift.CashRefundsTotal = totals.CashRefundsTotal;
            shift.CustomerPaymentsTotal = totals.CustomerPaymentsTotal;
            shift.ExpensesTotal = totals.ExpensesTotal;
            shift.ExpectedCash = totals.ExpectedCash;
            shift.ActualCash = dto.ActualCash;
            shift.Difference = dto.ActualCash - totals.ExpectedCash;
            shift.IsOpen = false;
            shift.ClosedAt = closedAt;

            if (!string.IsNullOrWhiteSpace(dto.Notes))
            {
                shift.Notes = dto.Notes.Trim();
            }

            await _context.SaveChangesAsync();

            return Ok(MapToDto(shift));
        }

        // GET: api/Shifts?from=&to=
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CashShiftResponseDto>>> GetHistory(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to)
        {
            var storeId = User.GetStoreId();
            var userId = User.GetUserId();
            var isOwner = User.IsOwner();

            var query = _context.CashShifts
                .AsNoTracking()
                .Where(s => s.StoreId == storeId);

            if (!isOwner)
            {
                query = query.Where(s => s.UserId == userId);
            }

            if (from.HasValue)
            {
                query = query.Where(s => s.OpenedAt >= from.Value);
            }

            if (to.HasValue)
            {
                query = query.Where(s => s.OpenedAt <= to.Value);
            }

            var shifts = await query
                .OrderByDescending(s => s.OpenedAt)
                .ToListAsync();

            return Ok(shifts.Select(MapToDto).ToList());
        }

        private async Task<ShiftTotals> CalculateTotalsAsync(CashShift shift, DateTime endTime, bool isShiftUserOwner)
        {
            var cashSalesTotal = await _context.Invoices
                .Where(i => i.StoreId == shift.StoreId
                    && i.CashierId == shift.UserId
                    && i.PaymentMethod == "Cash"
                    && i.CreatedAt >= shift.OpenedAt
                    && i.CreatedAt <= endTime)
                .SumAsync(i => (decimal?)i.Total) ?? 0m;

            var creditSalesTotal = await _context.Invoices
                .Where(i => i.StoreId == shift.StoreId
                    && i.CashierId == shift.UserId
                    && i.PaymentMethod == "Credit"
                    && i.CreatedAt >= shift.OpenedAt
                    && i.CreatedAt <= endTime)
                .SumAsync(i => (decimal?)i.Total) ?? 0m;

            var cashRefundsTotal = await _context.SalesReturns
                .Where(sr => sr.StoreId == shift.StoreId
                    && sr.ProcessedByUserId == shift.UserId
                    && sr.Invoice != null
                    && sr.Invoice.PaymentMethod == "Cash"
                    && sr.CreatedAt >= shift.OpenedAt
                    && sr.CreatedAt <= endTime)
                .SumAsync(sr => (decimal?)sr.TotalRefundAmount) ?? 0m;

            var customerPaymentsTotal = await _context.CustomerPayments
                .Where(cp => cp.StoreId == shift.StoreId
                    && cp.ReceivedByUserId == shift.UserId
                    && cp.PaidAt >= shift.OpenedAt
                    && cp.PaidAt <= endTime)
                .SumAsync(cp => (decimal?)cp.Amount) ?? 0m;

            decimal expensesTotal = 0m;
            if (isShiftUserOwner)
            {
                expensesTotal = await _context.Expenses
                    .Where(e => e.StoreId == shift.StoreId
                        && e.CreatedAt >= shift.OpenedAt
                        && e.CreatedAt <= endTime)
                    .SumAsync(e => (decimal?)e.Amount) ?? 0m;
            }

            var expectedCash = shift.OpeningBalance
                + cashSalesTotal
                + customerPaymentsTotal
                - cashRefundsTotal
                - expensesTotal;

            return new ShiftTotals(
                cashSalesTotal,
                creditSalesTotal,
                cashRefundsTotal,
                customerPaymentsTotal,
                expensesTotal,
                expectedCash);
        }

        private static CashShiftResponseDto MapToDto(CashShift s)
        {
            return new CashShiftResponseDto
            {
                Id = s.Id,
                StoreId = s.StoreId,
                UserId = s.UserId,
                UserName = s.UserName,
                OpenedAt = s.OpenedAt,
                ClosedAt = s.ClosedAt,
                IsOpen = s.IsOpen,
                OpeningBalance = s.OpeningBalance,
                CashSalesTotal = s.CashSalesTotal,
                CreditSalesTotal = s.CreditSalesTotal,
                CashRefundsTotal = s.CashRefundsTotal,
                CustomerPaymentsTotal = s.CustomerPaymentsTotal,
                ExpensesTotal = s.ExpensesTotal,
                ExpectedCash = s.ExpectedCash,
                ActualCash = s.ActualCash,
                Difference = s.Difference,
                Notes = s.Notes
            };
        }

        private sealed record ShiftTotals(
            decimal CashSalesTotal,
            decimal CreditSalesTotal,
            decimal CashRefundsTotal,
            decimal CustomerPaymentsTotal,
            decimal ExpensesTotal,
            decimal ExpectedCash);
    }
}
