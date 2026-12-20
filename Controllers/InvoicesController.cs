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
    public class InvoicesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public InvoicesController(AppDbContext context)
        {
            _context = context;
        }

        // POST: api/Invoices
        [HttpPost]
        public async Task<ActionResult<InvoiceResponseDto>> Create(CreateInvoiceDto dto)
        {
            var storeId = User.GetStoreId();
            var userId = User.GetUserId();
            var cashierName = User.GetFullName();
            var perms = await GetCurrentUserPermissionsAsync();

            var paymentMethod = NormalizePaymentMethod(dto.PaymentMethod);
            if (paymentMethod == null)
            {
                return BadRequest(new { message = "طريقة الدفع غير صالحة. يجب أن تكون Cash أو Credit." });
            }

            // فرض صلاحيات البائع على الخصم والبيع الآجل
            if (dto.Discount > 0 && !perms.CanGiveDiscount)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = "ليس لديك صلاحية منح خصم على الفواتير."
                });
            }

            if (paymentMethod == "Credit" && !perms.CanSellOnCredit)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = "ليس لديك صلاحية البيع الآجل (الدين)."
                });
            }

            var clientInvoiceId = string.IsNullOrWhiteSpace(dto.ClientInvoiceId)
                ? null
                : dto.ClientInvoiceId.Trim();

            // Idempotency check لمزامنة الفواتير أوفلاين بدون تكرار
            if (clientInvoiceId != null)
            {
                var existing = await _context.Invoices
                    .Include(i => i.Items)
                    .FirstOrDefaultAsync(i => i.StoreId == storeId && i.ClientInvoiceId == clientInvoiceId);

                if (existing != null)
                {
                    return Ok(MapToDto(existing, perms.CanViewCostAndProfit));
                }
            }

            // التحقق من العميل (إن وُجد) وتعبئة اسمه تلقائياً إن كان CustomerName فارغاً
            int? customerId = null;
            string? customerName = string.IsNullOrWhiteSpace(dto.CustomerName) ? null : dto.CustomerName.Trim();

            if (dto.CustomerId.HasValue)
            {
                var customer = await _context.Customers
                    .FirstOrDefaultAsync(c => c.Id == dto.CustomerId.Value && c.StoreId == storeId);

                if (customer == null)
                {
                    return BadRequest(new { message = "العميل المحدد غير موجود في هذا المتجر." });
                }

                customerId = customer.Id;
                if (string.IsNullOrWhiteSpace(customerName))
                {
                    customerName = customer.Name;
                }
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var productIds = dto.Items
                .Where(i => i.ProductId.HasValue)
                .Select(i => i.ProductId!.Value)
                .Distinct()
                .ToList();

            var productsById = productIds.Count > 0
                ? await _context.Products
                    .Where(p => p.StoreId == storeId && productIds.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id)
                : new Dictionary<int, Product>();

            var invoiceItems = new List<InvoiceItem>();
            decimal subtotal = 0;
            decimal totalCost = 0;

            foreach (var itemDto in dto.Items)
            {
                decimal unitCostPrice = 0;
                string productName = itemDto.ProductName.Trim();
                int? productId = null;

                if (itemDto.ProductId.HasValue && productsById.TryGetValue(itemDto.ProductId.Value, out var product))
                {
                    productId = product.Id;
                    unitCostPrice = product.CostPrice;
                    if (string.IsNullOrWhiteSpace(productName))
                    {
                        productName = product.Name;
                    }

                    // خصم المخزون بأمان
                    product.StockQuantity = Math.Max(0, product.StockQuantity - itemDto.Quantity);
                    product.UpdatedAt = DateTime.UtcNow;
                }

                var lineTotal = itemDto.UnitPrice * itemDto.Quantity;
                subtotal += lineTotal;
                totalCost += unitCostPrice * itemDto.Quantity;

                invoiceItems.Add(new InvoiceItem
                {
                    ProductId = productId,
                    ProductName = productName,
                    Quantity = itemDto.Quantity,
                    ReturnedQuantity = 0,
                    UnitPrice = itemDto.UnitPrice,
                    UnitCostPrice = unitCostPrice,
                    LineTotal = lineTotal
                });
            }

            var discount = Math.Min(dto.Discount, subtotal);
            var total = subtotal - discount;
            var totalProfit = total - totalCost;
            var isPaid = paymentMethod != "Credit";
            var now = DateTime.UtcNow;

            var invoice = new Invoice
            {
                ClientInvoiceId = clientInvoiceId,
                InvoiceNumber = GenerateInvoiceNumber(),
                StoreId = storeId,
                CashierId = userId,
                CashierName = cashierName,
                Subtotal = subtotal,
                Discount = discount,
                Total = total,
                TotalProfit = totalProfit,
                PaymentMethod = paymentMethod,
                CustomerId = customerId,
                CustomerName = customerName,
                PaidAmount = isPaid ? total : 0m,
                ReturnedAmount = 0m,
                IsPaid = isPaid,
                PaidAt = isPaid ? now : null,
                CreatedAt = now,
                Items = invoiceItems
            };

            _context.Invoices.Add(invoice);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CreatedAtAction(nameof(GetById), new { id = invoice.Id }, MapToDto(invoice, perms.CanViewCostAndProfit));
        }

        // GET: api/Invoices?from=&to=&paymentMethod=&isPaid=
        [HttpGet]
        public async Task<ActionResult<IEnumerable<InvoiceResponseDto>>> GetAll(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] string? paymentMethod,
            [FromQuery] bool? isPaid)
        {
            var storeId = User.GetStoreId();
            var userId = User.GetUserId();
            var perms = await GetCurrentUserPermissionsAsync();

            var query = _context.Invoices
                .Include(i => i.Items)
                .Where(i => i.StoreId == storeId);

            if (!perms.CanViewAllInvoices)
            {
                query = query.Where(i => i.CashierId == userId);
            }

            if (from.HasValue)
            {
                query = query.Where(i => i.CreatedAt >= from.Value);
            }

            if (to.HasValue)
            {
                query = query.Where(i => i.CreatedAt <= to.Value);
            }

            if (!string.IsNullOrWhiteSpace(paymentMethod))
            {
                var normalized = NormalizePaymentMethod(paymentMethod);
                if (normalized != null)
                {
                    query = query.Where(i => i.PaymentMethod == normalized);
                }
            }

            if (isPaid.HasValue)
            {
                query = query.Where(i => i.IsPaid == isPaid.Value);
            }

            var invoices = await query
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            return Ok(invoices.Select(i => MapToDto(i, perms.CanViewCostAndProfit)).ToList());
        }

        // GET: api/Invoices/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<InvoiceResponseDto>> GetById(int id)
        {
            var storeId = User.GetStoreId();
            var userId = User.GetUserId();
            var perms = await GetCurrentUserPermissionsAsync();

            var invoice = await _context.Invoices
                .Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.Id == id && i.StoreId == storeId);

            if (invoice == null)
            {
                return NotFound(new { message = "الفاتورة غير موجودة." });
            }

            if (!perms.CanViewAllInvoices && invoice.CashierId != userId)
            {
                return Forbid();
            }

            return Ok(MapToDto(invoice, perms.CanViewCostAndProfit));
        }

        // PATCH: api/Invoices/5/mark-paid
        [HttpPatch("{id:int}/mark-paid")]
        public async Task<ActionResult<InvoiceResponseDto>> MarkPaid(int id)
        {
            var storeId = User.GetStoreId();
            var userId = User.GetUserId();
            var perms = await GetCurrentUserPermissionsAsync();

            if (!perms.CanSellOnCredit)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = "ليس لديك صلاحية تسديد الفواتير الآجلة."
                });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var invoice = await _context.Invoices
                .Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.Id == id && i.StoreId == storeId);

            if (invoice == null)
            {
                await transaction.RollbackAsync();
                return NotFound(new { message = "الفاتورة غير موجودة." });
            }

            if (!invoice.IsPaid)
            {
                var now = DateTime.UtcNow;
                var targetPaidAmount = Math.Max(0m, invoice.Total - invoice.ReturnedAmount);
                var remainingToPay = Math.Max(0m, targetPaidAmount - invoice.PaidAmount);

                invoice.PaidAmount = targetPaidAmount;
                invoice.IsPaid = true;
                invoice.PaidAt = now;

                // تسجيل دفعة تلقائية في دفتر العميل إذا كانت الفاتورة مرتبطة بعميل
                if (invoice.CustomerId.HasValue && remainingToPay > 0m)
                {
                    _context.CustomerPayments.Add(new CustomerPayment
                    {
                        StoreId = storeId,
                        CustomerId = invoice.CustomerId.Value,
                        InvoiceId = invoice.Id,
                        Amount = remainingToPay,
                        Notes = $"تسديد كامل للفاتورة {invoice.InvoiceNumber}",
                        ReceivedByUserId = userId,
                        PaidAt = now
                    });
                }

                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();
            return Ok(MapToDto(invoice, perms.CanViewCostAndProfit));
        }

        // POST: api/Invoices/5/return
        [HttpPost("{id:int}/return")]
        [Authorize(Roles = "Owner")]
        public async Task<ActionResult<SalesReturnResponseDto>> ReturnItems(int id, CreateSalesReturnDto dto)
        {
            var storeId = User.GetStoreId();
            var userId = User.GetUserId();

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var invoice = await _context.Invoices
                .Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.Id == id && i.StoreId == storeId);

            if (invoice == null)
            {
                await transaction.RollbackAsync();
                return NotFound(new { message = "الفاتورة غير موجودة." });
            }

            var itemsById = invoice.Items.ToDictionary(i => i.Id);
            var requestedQuantities = dto.Items
                .GroupBy(x => x.InvoiceItemId)
                .Select(g => new { InvoiceItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
                .ToList();

            var productIdsToRestock = new List<int>();
            foreach (var req in requestedQuantities)
            {
                if (!itemsById.TryGetValue(req.InvoiceItemId, out var invItem))
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = $"الصنف رقم {req.InvoiceItemId} لا يتبع هذه الفاتورة." });
                }

                var availableToReturn = invItem.Quantity - invItem.ReturnedQuantity;
                if (req.Quantity <= 0 || req.Quantity > availableToReturn)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new
                    {
                        message = $"الكمية المطلوب إرجاعها للصنف '{invItem.ProductName}' غير صالحة (المتاح للإرجاع: {availableToReturn})."
                    });
                }

                if (invItem.ProductId.HasValue)
                {
                    productIdsToRestock.Add(invItem.ProductId.Value);
                }
            }

            var productsById = productIdsToRestock.Count > 0
                ? await _context.Products
                    .Where(p => p.StoreId == storeId && productIdsToRestock.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id)
                : new Dictionary<int, Product>();

            var now = DateTime.UtcNow;
            var returnItems = new List<SalesReturnItem>();
            decimal rawRefundTotal = 0m;
            decimal totalCostReturned = 0m;

            foreach (var req in requestedQuantities)
            {
                var invItem = itemsById[req.InvoiceItemId];
                var lineRefund = invItem.UnitPrice * req.Quantity;
                rawRefundTotal += lineRefund;
                totalCostReturned += invItem.UnitCostPrice * req.Quantity;

                invItem.ReturnedQuantity += req.Quantity;

                if (invItem.ProductId.HasValue && productsById.TryGetValue(invItem.ProductId.Value, out var product))
                {
                    product.StockQuantity += req.Quantity;
                    product.UpdatedAt = now;
                }

                returnItems.Add(new SalesReturnItem
                {
                    InvoiceItemId = invItem.Id,
                    ProductId = invItem.ProductId,
                    ProductName = invItem.ProductName,
                    Quantity = req.Quantity,
                    UnitPrice = invItem.UnitPrice,
                    UnitCostPrice = invItem.UnitCostPrice,
                    LineRefundTotal = lineRefund
                });
            }

            // ضبط مبلغ الاسترداد بحيث لا يتجاوز المتبقي غير المُرتجع من إجمالي الفاتورة
            var maxRefundable = Math.Max(0m, invoice.Total - invoice.ReturnedAmount);
            var totalRefundAmount = Math.Min(rawRefundTotal, maxRefundable);
            var totalProfitImpact = totalRefundAmount - totalCostReturned;

            invoice.ReturnedAmount += totalRefundAmount;

            if (invoice.PaymentMethod == "Credit" && !invoice.IsPaid &&
                (invoice.PaidAmount + invoice.ReturnedAmount >= invoice.Total))
            {
                invoice.IsPaid = true;
                invoice.PaidAt = now;
            }

            var salesReturn = new SalesReturn
            {
                StoreId = storeId,
                InvoiceId = invoice.Id,
                ProcessedByUserId = userId,
                Reason = string.IsNullOrWhiteSpace(dto.Reason) ? null : dto.Reason.Trim(),
                TotalRefundAmount = totalRefundAmount,
                TotalProfitImpact = totalProfitImpact,
                CreatedAt = now,
                Items = returnItems
            };

            _context.SalesReturns.Add(salesReturn);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new SalesReturnResponseDto
            {
                Id = salesReturn.Id,
                InvoiceId = salesReturn.InvoiceId,
                ProcessedByUserId = salesReturn.ProcessedByUserId,
                Reason = salesReturn.Reason,
                TotalRefundAmount = salesReturn.TotalRefundAmount,
                TotalProfitImpact = salesReturn.TotalProfitImpact,
                CreatedAt = salesReturn.CreatedAt,
                Items = salesReturn.Items.Select(x => new SalesReturnItemResponseDto
                {
                    Id = x.Id,
                    InvoiceItemId = x.InvoiceItemId,
                    ProductId = x.ProductId,
                    ProductName = x.ProductName,
                    Quantity = x.Quantity,
                    UnitPrice = x.UnitPrice,
                    UnitCostPrice = x.UnitCostPrice,
                    LineRefundTotal = x.LineRefundTotal
                }).ToList(),
                Invoice = MapToDto(invoice, true)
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

        private static string? NormalizePaymentMethod(string? value)
        {
            if (string.Equals(value, "Cash", StringComparison.OrdinalIgnoreCase))
                return "Cash";
            if (string.Equals(value, "Credit", StringComparison.OrdinalIgnoreCase))
                return "Credit";
            return null;
        }

        private static string GenerateInvoiceNumber()
        {
            return $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        }

        internal static InvoiceResponseDto MapToDto(Invoice i, bool canViewCostAndProfit)
        {
            var remainingAmount = Math.Max(0m, i.Total - i.ReturnedAmount - i.PaidAmount);

            string returnStatus;
            if (i.ReturnedAmount <= 0m && i.Items.All(item => item.ReturnedQuantity == 0))
            {
                returnStatus = "None";
            }
            else if (i.Items.Count > 0 && i.Items.All(item => item.ReturnedQuantity >= item.Quantity))
            {
                returnStatus = "Full";
            }
            else
            {
                returnStatus = "Partial";
            }

            return new InvoiceResponseDto
            {
                Id = i.Id,
                ClientInvoiceId = i.ClientInvoiceId,
                InvoiceNumber = i.InvoiceNumber,
                StoreId = i.StoreId,
                CashierId = i.CashierId,
                CashierName = i.CashierName,
                Subtotal = i.Subtotal,
                Discount = i.Discount,
                Total = i.Total,
                TotalProfit = canViewCostAndProfit ? i.TotalProfit : null,
                PaymentMethod = i.PaymentMethod,
                CustomerId = i.CustomerId,
                CustomerName = i.CustomerName,
                PaidAmount = i.PaidAmount,
                ReturnedAmount = i.ReturnedAmount,
                RemainingAmount = remainingAmount,
                ReturnStatus = returnStatus,
                IsPaid = i.IsPaid,
                PaidAt = i.PaidAt,
                CreatedAt = i.CreatedAt,
                Items = i.Items.Select(item => new InvoiceItemResponseDto
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    ReturnedQuantity = item.ReturnedQuantity,
                    UnitPrice = item.UnitPrice,
                    UnitCostPrice = canViewCostAndProfit ? item.UnitCostPrice : null,
                    LineTotal = item.LineTotal
                }).ToList()
            };
        }
    }
}
