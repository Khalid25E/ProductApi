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
    public class CategoriesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CategoriesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<CategoryResponseDto>>> GetAll()
        {
            var storeId = User.GetStoreId();

            var categories = await _context.Categories
                .Where(c => c.StoreId == storeId)
                .OrderBy(c => c.Name)
                .Select(c => new CategoryResponseDto
                {
                    Id = c.Id,
                    Name = c.Name
                })
                .ToListAsync();

            return Ok(categories);
        }

        [HttpPost]
        [Authorize(Roles = "Owner")]
        public async Task<ActionResult<CategoryResponseDto>> Create(CategoryUpsertDto dto)
        {
            var storeId = User.GetStoreId();

            var category = new Category
            {
                Name = dto.Name.Trim(),
                StoreId = storeId
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetAll), new { id = category.Id }, new CategoryResponseDto
            {
                Id = category.Id,
                Name = category.Name
            });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Owner")]
        public async Task<ActionResult<CategoryResponseDto>> Update(int id, CategoryUpsertDto dto)
        {
            var storeId = User.GetStoreId();

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id && c.StoreId == storeId);

            if (category == null)
            {
                return NotFound(new { message = "القسم غير موجود." });
            }

            category.Name = dto.Name.Trim();
            await _context.SaveChangesAsync();

            return Ok(new CategoryResponseDto
            {
                Id = category.Id,
                Name = category.Name
            });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Delete(int id)
        {
            var storeId = User.GetStoreId();

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id && c.StoreId == storeId);

            if (category == null)
            {
                return NotFound(new { message = "القسم غير موجود." });
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
