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
    public class PurchasesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PurchasesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Purchases?from=&to=
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PurchaseResponseDto>>> GetAll(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to)
        {
            var storeId = User.GetStoreId();

            var query = _context.Purchases
                .Include(p => p.Items)
                .Where(p => p.StoreId == storeId);

            if (from.HasValue)
            {
                query = query.Where(p => p.CreatedAt >= from.Value);
            }

            if (to.HasValue)
            {
                query = query.Where(p => p.CreatedAt <= to.Value);
            }

            var purchases = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return Ok(purchases.Select(MapToDto).ToList());
        }

        // POST: api/Purchases
        [HttpPost]
        public async Task<ActionResult<PurchaseResponseDto>> Create(CreatePurchaseDto dto)
        {
            var storeId = User.GetStoreId();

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

            var purchaseItems = new List<PurchaseItem>();
            decimal totalAmount = 0;
            var now = DateTime.UtcNow;

            foreach (var itemDto in dto.Items)
            {
                int? productId = null;
                string productName = itemDto.ProductName?.Trim() ?? string.Empty;

                if (itemDto.ProductId.HasValue)
                {
                    if (!productsById.TryGetValue(itemDto.ProductId.Value, out var product))
                    {
                        await transaction.RollbackAsync();
                        return BadRequest(new { message = $"المنتج رقم {itemDto.ProductId.Value} غير موجود في هذا المتجر." });
                    }

                    productId = product.Id;
                    if (string.IsNullOrWhiteSpace(productName))
                    {
                        productName = product.Name;
                    }

                    // زيادة المخزون وتحديث سعر التكلفة تلقائياً
                    product.StockQuantity += itemDto.Quantity;
                    product.CostPrice = itemDto.UnitCost;
                    product.UpdatedAt = now;
                }
                else if (string.IsNullOrWhiteSpace(productName))
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = "يجب تحديد المنتج أو اسم الصنف في كل بند." });
                }

                var lineTotal = itemDto.UnitCost * itemDto.Quantity;
                totalAmount += lineTotal;

                purchaseItems.Add(new PurchaseItem
                {
                    ProductId = productId,
                    ProductName = productName,
                    Quantity = itemDto.Quantity,
                    UnitCost = itemDto.UnitCost,
                    LineTotal = lineTotal
                });
            }

            var purchase = new Purchase
            {
                PurchaseNumber = GeneratePurchaseNumber(),
                StoreId = storeId,
                SupplierName = dto.SupplierName.Trim(),
                TotalAmount = totalAmount,
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                CreatedAt = now,
                Items = purchaseItems
            };

            _context.Purchases.Add(purchase);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CreatedAtAction(nameof(GetAll), new { id = purchase.Id }, MapToDto(purchase));
        }

        // DELETE: api/Purchases/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var storeId = User.GetStoreId();

            var purchase = await _context.Purchases
                .FirstOrDefaultAsync(p => p.Id == id && p.StoreId == storeId);

            if (purchase == null)
            {
                return NotFound(new { message = "فاتورة المشتريات غير موجودة." });
            }

            _context.Purchases.Remove(purchase);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private static string GeneratePurchaseNumber()
        {
            return $"PUR-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        }

        private static PurchaseResponseDto MapToDto(Purchase p)
        {
            return new PurchaseResponseDto
            {
                Id = p.Id,
                PurchaseNumber = p.PurchaseNumber,
                StoreId = p.StoreId,
                SupplierName = p.SupplierName,
                TotalAmount = p.TotalAmount,
                Notes = p.Notes,
                CreatedAt = p.CreatedAt,
                Items = p.Items.Select(item => new PurchaseItemResponseDto
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitCost = item.UnitCost,
                    LineTotal = item.LineTotal
                }).ToList()
            };
        }
    }
}
