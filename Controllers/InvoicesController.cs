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
            var isOwner = User.IsOwner();

            var paymentMethod = NormalizePaymentMethod(dto.PaymentMethod);
            if (paymentMethod == null)
            {
                return BadRequest(new { message = "طريقة الدفع غير صالحة. يجب أن تكون Cash أو Credit." });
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
                    return Ok(MapToDto(existing, isOwner));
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
                    UnitPrice = itemDto.UnitPrice,
                    UnitCostPrice = unitCostPrice,
                    LineTotal = lineTotal
                });
            }

            var discount = Math.Min(dto.Discount, subtotal);
            var total = subtotal - discount;
            var totalProfit = total - totalCost;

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
                CustomerName = string.IsNullOrWhiteSpace(dto.CustomerName) ? null : dto.CustomerName.Trim(),
                CreatedAt = DateTime.UtcNow,
                Items = invoiceItems
            };

            _context.Invoices.Add(invoice);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CreatedAtAction(nameof(GetById), new { id = invoice.Id }, MapToDto(invoice, isOwner));
        }

        // GET: api/Invoices?from=&to=&paymentMethod=
        [HttpGet]
        public async Task<ActionResult<IEnumerable<InvoiceResponseDto>>> GetAll(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] string? paymentMethod)
        {
            var storeId = User.GetStoreId();
            var userId = User.GetUserId();
            var isOwner = User.IsOwner();

            var query = _context.Invoices
                .Include(i => i.Items)
                .Where(i => i.StoreId == storeId);

            if (!isOwner)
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

            var invoices = await query
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            return Ok(invoices.Select(i => MapToDto(i, isOwner)).ToList());
        }

        // GET: api/Invoices/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<InvoiceResponseDto>> GetById(int id)
        {
            var storeId = User.GetStoreId();
            var userId = User.GetUserId();
            var isOwner = User.IsOwner();

            var invoice = await _context.Invoices
                .Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.Id == id && i.StoreId == storeId);

            if (invoice == null)
            {
                return NotFound(new { message = "الفاتورة غير موجودة." });
            }

            if (!isOwner && invoice.CashierId != userId)
            {
                return Forbid();
            }

            return Ok(MapToDto(invoice, isOwner));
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

        private static InvoiceResponseDto MapToDto(Invoice i, bool isOwner)
        {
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
                TotalProfit = isOwner ? i.TotalProfit : null,
                PaymentMethod = i.PaymentMethod,
                CustomerName = i.CustomerName,
                CreatedAt = i.CreatedAt,
                Items = i.Items.Select(item => new InvoiceItemResponseDto
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    UnitCostPrice = isOwner ? item.UnitCostPrice : null,
                    LineTotal = item.LineTotal
                }).ToList()
            };
        }
    }
}
