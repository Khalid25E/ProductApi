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
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ProductsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Products?expiringSoon=
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductResponseDto>>> GetAll([FromQuery] bool? expiringSoon)
        {
            var storeId = User.GetStoreId();
            var canViewCost = await CanViewCostAndProfitAsync();

            var query = _context.Products
                .Include(p => p.Category)
                .Where(p => p.StoreId == storeId);

            if (expiringSoon == true)
            {
                var cutoff = DateTime.UtcNow.Date.AddDays(30);
                query = query.Where(p => p.ExpiryDate != null && p.ExpiryDate <= cutoff);
            }

            var products = await query
                .OrderBy(p => p.Name)
                .ToListAsync();

            return Ok(products.Select(p => MapToDto(p, canViewCost)).ToList());
        }

        // GET: api/Products/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProductResponseDto>> GetById(int id)
        {
            var storeId = User.GetStoreId();
            var canViewCost = await CanViewCostAndProfitAsync();

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id && p.StoreId == storeId);

            if (product == null)
            {
                return NotFound(new { message = "المنتج غير موجود." });
            }

            return Ok(MapToDto(product, canViewCost));
        }

        // GET: api/Products/barcode/{barcode}
        [HttpGet("barcode/{barcode}")]
        public async Task<ActionResult<ProductResponseDto>> GetByBarcode(string barcode)
        {
            var storeId = User.GetStoreId();
            var canViewCost = await CanViewCostAndProfitAsync();
            var normalizedBarcode = barcode.Trim();

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.StoreId == storeId && p.Barcode == normalizedBarcode);

            if (product == null)
            {
                return NotFound(new { message = "لم يتم العثور على منتج بهذا الباركود." });
            }

            return Ok(MapToDto(product, canViewCost));
        }

        // POST: api/Products
        [HttpPost]
        public async Task<ActionResult<ProductResponseDto>> Create(ProductUpsertDto dto)
        {
            var (canManage, canViewCost) = await GetProductPermissionsAsync();
            if (!canManage)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = "ليس لديك صلاحية إضافة المنتجات."
                });
            }

            if (dto.SecondaryUnitFactor.HasValue && dto.SecondaryUnitFactor.Value <= 1)
            {
                return BadRequest(new { message = "معامل الوحدة الكبرى (SecondaryUnitFactor) يجب أن يكون أكبر من 1." });
            }

            var storeId = User.GetStoreId();

            if (dto.CategoryId.HasValue)
            {
                var categoryExists = await _context.Categories
                    .AnyAsync(c => c.Id == dto.CategoryId.Value && c.StoreId == storeId);
                if (!categoryExists)
                {
                    return BadRequest(new { message = "القسم المحدد غير موجود في هذا المتجر." });
                }
            }

            var product = new Product
            {
                Name = dto.Name.Trim(),
                Price = dto.Price,
                CostPrice = dto.CostPrice,
                StockQuantity = dto.StockQuantity,
                MinStockAlert = dto.MinStockAlert,
                Barcode = string.IsNullOrWhiteSpace(dto.Barcode) ? null : dto.Barcode.Trim(),
                ExpiryDate = dto.ExpiryDate,
                UnitName = string.IsNullOrWhiteSpace(dto.UnitName) ? "حبة" : dto.UnitName.Trim(),
                SecondaryUnitName = string.IsNullOrWhiteSpace(dto.SecondaryUnitName) ? null : dto.SecondaryUnitName.Trim(),
                SecondaryUnitFactor = dto.SecondaryUnitFactor,
                SecondaryUnitPrice = dto.SecondaryUnitPrice,
                CategoryId = dto.CategoryId,
                StoreId = storeId,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            if (product.CategoryId.HasValue)
            {
                await _context.Entry(product).Reference(p => p.Category).LoadAsync();
            }

            return CreatedAtAction(nameof(GetById), new { id = product.Id }, MapToDto(product, canViewCost));
        }

        // PUT: api/Products/5
        [HttpPut("{id:int}")]
        public async Task<ActionResult<ProductResponseDto>> Update(int id, ProductUpsertDto dto)
        {
            var (canManage, canViewCost) = await GetProductPermissionsAsync();
            if (!canManage)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = "ليس لديك صلاحية تعديل المنتجات."
                });
            }

            if (dto.SecondaryUnitFactor.HasValue && dto.SecondaryUnitFactor.Value <= 1)
            {
                return BadRequest(new { message = "معامل الوحدة الكبرى (SecondaryUnitFactor) يجب أن يكون أكبر من 1." });
            }

            var storeId = User.GetStoreId();

            var existing = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.StoreId == storeId);

            if (existing == null)
            {
                return NotFound(new { message = "المنتج غير موجود." });
            }

            if (dto.CategoryId.HasValue)
            {
                var categoryExists = await _context.Categories
                    .AnyAsync(c => c.Id == dto.CategoryId.Value && c.StoreId == storeId);
                if (!categoryExists)
                {
                    return BadRequest(new { message = "القسم المحدد غير موجود في هذا المتجر." });
                }
            }

            existing.Name = dto.Name.Trim();
            existing.Price = dto.Price;
            if (canViewCost)
            {
                existing.CostPrice = dto.CostPrice;
            }
            existing.StockQuantity = dto.StockQuantity;
            existing.MinStockAlert = dto.MinStockAlert;
            existing.Barcode = string.IsNullOrWhiteSpace(dto.Barcode) ? null : dto.Barcode.Trim();
            existing.ExpiryDate = dto.ExpiryDate;
            existing.UnitName = string.IsNullOrWhiteSpace(dto.UnitName) ? "حبة" : dto.UnitName.Trim();
            existing.SecondaryUnitName = string.IsNullOrWhiteSpace(dto.SecondaryUnitName) ? null : dto.SecondaryUnitName.Trim();
            existing.SecondaryUnitFactor = dto.SecondaryUnitFactor;
            existing.SecondaryUnitPrice = dto.SecondaryUnitPrice;
            existing.CategoryId = dto.CategoryId;
            existing.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            if (existing.CategoryId.HasValue)
            {
                await _context.Entry(existing).Reference(p => p.Category).LoadAsync();
            }
            else
            {
                existing.Category = null;
            }

            return Ok(MapToDto(existing, canViewCost));
        }

        // DELETE: api/Products/5
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Delete(int id)
        {
            var storeId = User.GetStoreId();

            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.StoreId == storeId);

            if (product == null)
            {
                return NotFound(new { message = "المنتج غير موجود." });
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private async Task<bool> CanViewCostAndProfitAsync()
        {
            if (User.IsOwner()) return true;
            var userId = User.GetUserId();
            var user = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);
            return user?.CanViewCostAndProfit ?? false;
        }

        private async Task<(bool canManage, bool canViewCost)> GetProductPermissionsAsync()
        {
            if (User.IsOwner()) return (true, true);
            var userId = User.GetUserId();
            var user = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);
            return (user?.CanManageProducts ?? false, user?.CanViewCostAndProfit ?? false);
        }

        private static ProductResponseDto MapToDto(Product p, bool canViewCost)
        {
            var today = DateTime.UtcNow.Date;
            var isExpired = p.ExpiryDate.HasValue && p.ExpiryDate.Value.Date < today;
            var isExpiringSoon = p.ExpiryDate.HasValue && !isExpired && p.ExpiryDate.Value.Date <= today.AddDays(30);

            return new ProductResponseDto
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                CostPrice = canViewCost ? p.CostPrice : null,
                StockQuantity = p.StockQuantity,
                MinStockAlert = p.MinStockAlert,
                Barcode = p.Barcode,
                ExpiryDate = p.ExpiryDate,
                IsExpired = isExpired,
                IsExpiringSoon = isExpiringSoon,
                UnitName = string.IsNullOrWhiteSpace(p.UnitName) ? "حبة" : p.UnitName,
                SecondaryUnitName = p.SecondaryUnitName,
                SecondaryUnitFactor = p.SecondaryUnitFactor,
                SecondaryUnitPrice = p.SecondaryUnitPrice,
                CategoryId = p.CategoryId,
                CategoryName = p.Category?.Name,
                StoreId = p.StoreId,
                UpdatedAt = p.UpdatedAt
            };
        }
    }
}
