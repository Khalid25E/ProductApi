using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductsApi.Data;
using ProductsApi.DTOs;
using ProductsApi.Extensions;

namespace ProductsApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class StoreController : ControllerBase
    {
        private readonly AppDbContext _context;

        public StoreController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<StoreResponseDto>> Get()
        {
            var storeId = User.GetStoreId();
            var store = await _context.Stores.FindAsync(storeId);
            if (store == null)
            {
                return NotFound(new { message = "المتجر غير موجود." });
            }

            return Ok(new StoreResponseDto
            {
                Id = store.Id,
                Name = store.Name,
                Currency = store.Currency,
                CreatedAt = store.CreatedAt
            });
        }

        [HttpPut]
        [Authorize(Roles = "Owner")]
        public async Task<ActionResult<StoreResponseDto>> Update(UpdateStoreDto dto)
        {
            var storeId = User.GetStoreId();
            var store = await _context.Stores.FindAsync(storeId);
            if (store == null)
            {
                return NotFound(new { message = "المتجر غير موجود." });
            }

            store.Name = dto.Name.Trim();
            store.Currency = dto.Currency.Trim();
            await _context.SaveChangesAsync();

            return Ok(new StoreResponseDto
            {
                Id = store.Id,
                Name = store.Name,
                Currency = store.Currency,
                CreatedAt = store.CreatedAt
            });
        }
    }
}
