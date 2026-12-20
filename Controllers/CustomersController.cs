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
    [Authorize]
    public class CustomersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CustomersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Customers?search=&onlyWithDebt=
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CustomerSummaryDto>>> GetAll(
            [FromQuery] string? search,
            [FromQuery] bool? onlyWithDebt)
        {
            var storeId = User.GetStoreId();

            var query = _context.Customers.Where(c => c.StoreId == storeId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(c => c.Name.Contains(term) || (c.Phone != null && c.Phone.Contains(term)));
            }

            var customers = await query.ToListAsync();
            var customerIds = customers.Select(c => c.Id).ToList();

            var creditInvoices = customerIds.Count > 0
                ? await _context.Invoices
                    .Where(i => i.StoreId == storeId && i.CustomerId != null && customerIds.Contains(i.CustomerId.Value) && i.PaymentMethod == "Credit")
                    .Select(i => new
                    {
                        CustomerId = i.CustomerId!.Value,
                        i.Total,
                        i.ReturnedAmount,
                        i.PaidAmount,
                        i.IsPaid,
                        i.CreatedAt
                    })
                    .ToListAsync()
                : [];

            var paymentDates = customerIds.Count > 0
                ? await _context.CustomerPayments
                    .Where(cp => cp.StoreId == storeId && customerIds.Contains(cp.CustomerId))
                    .Select(cp => new { cp.CustomerId, cp.PaidAt })
                    .ToListAsync()
                : [];

            var invoicesByCustomer = creditInvoices.GroupBy(i => i.CustomerId).ToDictionary(g => g.Key, g => g.ToList());
            var paymentsByCustomer = paymentDates.GroupBy(p => p.CustomerId).ToDictionary(g => g.Key, g => g.ToList());

            var summaries = customers.Select(c =>
            {
                invoicesByCustomer.TryGetValue(c.Id, out var custInvoices);
                paymentsByCustomer.TryGetValue(c.Id, out var custPayments);

                var totalCredit = custInvoices?.Sum(i => Math.Max(0m, i.Total - i.ReturnedAmount)) ?? 0m;
                var totalPaid = custInvoices?.Sum(i => i.PaidAmount) ?? 0m;
                var remainingDebt = custInvoices?.Where(i => !i.IsPaid).Sum(i => Math.Max(0m, i.Total - i.ReturnedAmount - i.PaidAmount)) ?? 0m;
                var unpaidCount = custInvoices?.Count(i => !i.IsPaid && (i.Total - i.ReturnedAmount - i.PaidAmount) > 0m) ?? 0;

                DateTime? lastInv = custInvoices != null && custInvoices.Count > 0 ? custInvoices.Max(i => i.CreatedAt) : null;
                DateTime? lastPay = custPayments != null && custPayments.Count > 0 ? custPayments.Max(p => p.PaidAt) : null;
                DateTime? lastTx = (lastInv, lastPay) switch
                {
                    (DateTime a, DateTime b) => a > b ? a : b,
                    (DateTime a, null) => a,
                    (null, DateTime b) => b,
                    _ => null
                };

                return new CustomerSummaryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Phone = c.Phone,
                    Notes = c.Notes,
                    CreatedAt = c.CreatedAt,
                    TotalCredit = totalCredit,
                    TotalPaid = totalPaid,
                    RemainingDebt = remainingDebt,
                    UnpaidInvoicesCount = unpaidCount,
                    LastTransactionAt = lastTx
                };
            });

            if (onlyWithDebt == true)
            {
                summaries = summaries.Where(s => s.RemainingDebt > 0m);
            }

            var ordered = summaries
                .OrderByDescending(s => s.RemainingDebt)
                .ThenBy(s => s.Name)
                .ToList();

            return Ok(ordered);
        }

        // GET: api/Customers/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<CustomerStatementDto>> GetStatement(int id)
        {
            var storeId = User.GetStoreId();
            var perms = await GetCurrentUserPermissionsAsync();

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == id && c.StoreId == storeId);

            if (customer == null)
            {
                return NotFound(new { message = "العميل غير موجود." });
            }

            var creditInvoices = await _context.Invoices
                .Include(i => i.Items)
                .Where(i => i.StoreId == storeId && i.CustomerId == id && i.PaymentMethod == "Credit")
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            var payments = await _context.CustomerPayments
                .Where(cp => cp.StoreId == storeId && cp.CustomerId == id)
                .OrderByDescending(cp => cp.PaidAt)
                .Select(cp => new CustomerPaymentResponseDto
                {
                    Id = cp.Id,
                    CustomerId = cp.CustomerId,
                    InvoiceId = cp.InvoiceId,
                    Amount = cp.Amount,
                    Notes = cp.Notes,
                    ReceivedByUserId = cp.ReceivedByUserId,
                    PaidAt = cp.PaidAt
                })
                .ToListAsync();

            var totalCredit = creditInvoices.Sum(i => Math.Max(0m, i.Total - i.ReturnedAmount));
            var totalPaid = creditInvoices.Sum(i => i.PaidAmount);
            var remainingDebt = creditInvoices.Where(i => !i.IsPaid).Sum(i => Math.Max(0m, i.Total - i.ReturnedAmount - i.PaidAmount));
            var unpaidCount = creditInvoices.Count(i => !i.IsPaid && (i.Total - i.ReturnedAmount - i.PaidAmount) > 0m);

            DateTime? lastInv = creditInvoices.Count > 0 ? creditInvoices.Max(i => i.CreatedAt) : null;
            DateTime? lastPay = payments.Count > 0 ? payments.Max(p => p.PaidAt) : null;
            DateTime? lastTx = (lastInv, lastPay) switch
            {
                (DateTime a, DateTime b) => a > b ? a : b,
                (DateTime a, null) => a,
                (null, DateTime b) => b,
                _ => null
            };

            return Ok(new CustomerStatementDto
            {
                Customer = new CustomerSummaryDto
                {
                    Id = customer.Id,
                    Name = customer.Name,
                    Phone = customer.Phone,
                    Notes = customer.Notes,
                    CreatedAt = customer.CreatedAt,
                    TotalCredit = totalCredit,
                    TotalPaid = totalPaid,
                    RemainingDebt = remainingDebt,
                    UnpaidInvoicesCount = unpaidCount,
                    LastTransactionAt = lastTx
                },
                CreditInvoices = creditInvoices.Select(i => InvoicesController.MapToDto(i, perms.CanViewCostAndProfit)).ToList(),
                Payments = payments
            });
        }

        // POST: api/Customers
        [HttpPost]
        public async Task<ActionResult<CustomerSummaryDto>> Create(CustomerUpsertDto dto)
        {
            var perms = await GetCurrentUserPermissionsAsync();
            if (!perms.CanSellOnCredit)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = "ليس لديك صلاحية إضافة العملاء."
                });
            }

            var storeId = User.GetStoreId();

            var customer = new Customer
            {
                StoreId = storeId,
                Name = dto.Name.Trim(),
                Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim(),
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetStatement), new { id = customer.Id }, new CustomerSummaryDto
            {
                Id = customer.Id,
                Name = customer.Name,
                Phone = customer.Phone,
                Notes = customer.Notes,
                CreatedAt = customer.CreatedAt
            });
        }

        // PUT: api/Customers/5
        [HttpPut("{id:int}")]
        public async Task<ActionResult<CustomerSummaryDto>> Update(int id, CustomerUpsertDto dto)
        {
            var perms = await GetCurrentUserPermissionsAsync();
            if (!perms.CanSellOnCredit)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = "ليس لديك صلاحية تعديل بيانات العملاء."
                });
            }

            var storeId = User.GetStoreId();
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == id && c.StoreId == storeId);

            if (customer == null)
            {
                return NotFound(new { message = "العميل غير موجود." });
            }

            customer.Name = dto.Name.Trim();
            customer.Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();
            customer.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

            await _context.SaveChangesAsync();

            return Ok(new CustomerSummaryDto
            {
                Id = customer.Id,
                Name = customer.Name,
                Phone = customer.Phone,
                Notes = customer.Notes,
                CreatedAt = customer.CreatedAt
            });
        }

        // DELETE: api/Customers/5
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Delete(int id)
        {
            var storeId = User.GetStoreId();
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == id && c.StoreId == storeId);

            if (customer == null)
            {
                return NotFound(new { message = "العميل غير موجود." });
            }

            var unpaidInvoices = await _context.Invoices
                .Where(i => i.StoreId == storeId && i.CustomerId == id && i.PaymentMethod == "Credit" && !i.IsPaid)
                .Select(i => new { i.Total, i.ReturnedAmount, i.PaidAmount })
                .ToListAsync();

            var remainingDebt = unpaidInvoices.Sum(i => Math.Max(0m, i.Total - i.ReturnedAmount - i.PaidAmount));
            if (remainingDebt > 0m)
            {
                return BadRequest(new
                {
                    message = $"لا يمكن حذف العميل لأن لديه رصيد دين غير مسدد ({remainingDebt:0.##})."
                });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var payments = await _context.CustomerPayments
                .Where(cp => cp.StoreId == storeId && cp.CustomerId == id)
                .ToListAsync();
            if (payments.Count > 0)
            {
                _context.CustomerPayments.RemoveRange(payments);
            }

            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return NoContent();
        }

        // POST: api/Customers/5/payments
        [HttpPost("{id:int}/payments")]
        public async Task<IActionResult> RecordPayment(int id, CreateCustomerPaymentDto dto)
        {
            var perms = await GetCurrentUserPermissionsAsync();
            if (!perms.CanSellOnCredit)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = "ليس لديك صلاحية استلام دفعات الديون."
                });
            }

            if (dto.Amount <= 0m)
            {
                return BadRequest(new { message = "يجب أن يكون مبلغ الدفعة أكبر من صفر." });
            }

            var storeId = User.GetStoreId();
            var userId = User.GetUserId();

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == id && c.StoreId == storeId);

            if (customer == null)
            {
                await transaction.RollbackAsync();
                return NotFound(new { message = "العميل غير موجود." });
            }

            var unpaidInvoices = await _context.Invoices
                .Where(i => i.StoreId == storeId && i.CustomerId == id && i.PaymentMethod == "Credit" && !i.IsPaid)
                .OrderBy(i => i.CreatedAt)
                .ThenBy(i => i.Id)
                .ToListAsync();

            var totalRemainingDebt = unpaidInvoices.Sum(i => Math.Max(0m, i.Total - i.ReturnedAmount - i.PaidAmount));
            if (totalRemainingDebt <= 0m)
            {
                await transaction.RollbackAsync();
                return BadRequest(new { message = "لا يوجد رصيد دين متبقي على هذا العميل." });
            }

            if (dto.Amount > totalRemainingDebt)
            {
                await transaction.RollbackAsync();
                return BadRequest(new
                {
                    message = $"مبلغ الدفعة ({dto.Amount:0.##}) يتجاوز إجمالي الدين المتبقي للعميل ({totalRemainingDebt:0.##})."
                });
            }

            var now = DateTime.UtcNow;

            if (dto.InvoiceId.HasValue)
            {
                var targetInvoice = unpaidInvoices.FirstOrDefault(i => i.Id == dto.InvoiceId.Value);
                if (targetInvoice == null)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = "الفاتورة المحددة غير موجودة أو مسددة مسبقاً أو لا تتبع هذا العميل." });
                }

                var invoiceRemaining = Math.Max(0m, targetInvoice.Total - targetInvoice.ReturnedAmount - targetInvoice.PaidAmount);
                if (dto.Amount > invoiceRemaining)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new
                    {
                        message = $"مبلغ الدفعة ({dto.Amount:0.##}) يتجاوز المتبقي على الفاتورة ({invoiceRemaining:0.##})."
                    });
                }

                targetInvoice.PaidAmount += dto.Amount;
                if (targetInvoice.PaidAmount + targetInvoice.ReturnedAmount >= targetInvoice.Total)
                {
                    targetInvoice.IsPaid = true;
                    targetInvoice.PaidAt = now;
                }
            }
            else
            {
                var remainingToAllocate = dto.Amount;
                foreach (var invoice in unpaidInvoices)
                {
                    if (remainingToAllocate <= 0m) break;

                    var invoiceRemaining = Math.Max(0m, invoice.Total - invoice.ReturnedAmount - invoice.PaidAmount);
                    if (invoiceRemaining <= 0m) continue;

                    var applied = Math.Min(remainingToAllocate, invoiceRemaining);
                    invoice.PaidAmount += applied;
                    remainingToAllocate -= applied;

                    if (invoice.PaidAmount + invoice.ReturnedAmount >= invoice.Total)
                    {
                        invoice.IsPaid = true;
                        invoice.PaidAt = now;
                    }
                }
            }

            var payment = new CustomerPayment
            {
                StoreId = storeId,
                CustomerId = id,
                InvoiceId = dto.InvoiceId,
                Amount = dto.Amount,
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                ReceivedByUserId = userId,
                PaidAt = now
            };

            _context.CustomerPayments.Add(payment);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var newRemainingDebt = Math.Max(0m, totalRemainingDebt - dto.Amount);

            return Ok(new
            {
                message = "تم تسجيل الدفعة بنجاح.",
                payment = new CustomerPaymentResponseDto
                {
                    Id = payment.Id,
                    CustomerId = payment.CustomerId,
                    InvoiceId = payment.InvoiceId,
                    Amount = payment.Amount,
                    Notes = payment.Notes,
                    ReceivedByUserId = payment.ReceivedByUserId,
                    PaidAt = payment.PaidAt
                },
                remainingDebt = newRemainingDebt
            });
        }

        private async Task<StaffPermissionsDto> GetCurrentUserPermissionsAsync()
        {
            if (User.IsOwner())
            {
                return new StaffPermissionsDto
                {
                    CanGiveDiscount = true,
                    CanSellOnCredit = true,
                    CanManageProducts = true,
                    CanViewCostAndProfit = true,
                    CanViewAllInvoices = true
                };
            }

            var userId = User.GetUserId();
            var user = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return new StaffPermissionsDto();
            }

            return new StaffPermissionsDto
            {
                CanGiveDiscount = user.CanGiveDiscount,
                CanSellOnCredit = user.CanSellOnCredit,
                CanManageProducts = user.CanManageProducts,
                CanViewCostAndProfit = user.CanViewCostAndProfit,
                CanViewAllInvoices = user.CanViewAllInvoices
            };
        }
    }
}
