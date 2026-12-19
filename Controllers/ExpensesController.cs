using Microsoft.AspNetCore.Authorization;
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
    [Authorize(Roles = "Owner")]
    public class ExpensesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ExpensesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Expenses?from=&to=
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ExpenseResponseDto>>> GetAll(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to)
        {
            var storeId = User.GetStoreId();

            var query = _context.Expenses
                .Where(e => e.StoreId == storeId);

            if (from.HasValue)
            {
                query = query.Where(e => e.ExpenseDate >= from.Value);
            }

            if (to.HasValue)
            {
                query = query.Where(e => e.ExpenseDate <= to.Value);
            }

            var expenses = await query
                .OrderByDescending(e => e.ExpenseDate)
                .ThenByDescending(e => e.CreatedAt)
                .Select(e => new ExpenseResponseDto
                {
                    Id = e.Id,
                    StoreId = e.StoreId,
                    Title = e.Title,
                    Category = e.Category,
                    Amount = e.Amount,
                    Notes = e.Notes,
                    ExpenseDate = e.ExpenseDate,
                    CreatedAt = e.CreatedAt
                })
                .ToListAsync();

            return Ok(expenses);
        }

        // POST: api/Expenses
        [HttpPost]
        public async Task<ActionResult<ExpenseResponseDto>> Create(CreateExpenseDto dto)
        {
            var storeId = User.GetStoreId();
            var now = DateTime.UtcNow;

            var expense = new Expense
            {
                StoreId = storeId,
                Title = dto.Title.Trim(),
                Category = string.IsNullOrWhiteSpace(dto.Category) ? "عام" : dto.Category.Trim(),
                Amount = dto.Amount,
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                ExpenseDate = dto.ExpenseDate ?? now,
                CreatedAt = now
            };

            _context.Expenses.Add(expense);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetAll), new { id = expense.Id }, new ExpenseResponseDto
            {
                Id = expense.Id,
                StoreId = expense.StoreId,
                Title = expense.Title,
                Category = expense.Category,
                Amount = expense.Amount,
                Notes = expense.Notes,
                ExpenseDate = expense.ExpenseDate,
                CreatedAt = expense.CreatedAt
            });
        }

        // DELETE: api/Expenses/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var storeId = User.GetStoreId();

            var expense = await _context.Expenses
                .FirstOrDefaultAsync(e => e.Id == id && e.StoreId == storeId);

            if (expense == null)
            {
                return NotFound(new { message = "المصروف غير موجود." });
            }

            _context.Expenses.Remove(expense);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
