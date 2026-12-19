using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductsApi.DTOs;
using ProductsApi.Extensions;
using ProductsApi.Models;

namespace ProductsApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Owner")]
    public class StaffController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public StaffController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<StaffResponseDto>>> GetAll()
        {
            var storeId = User.GetStoreId();
            var currentUserId = User.GetUserId();

            var staff = await _userManager.Users
                .Where(u => u.StoreId == storeId && u.Id != currentUserId)
                .OrderBy(u => u.FullName)
                .Select(u => new StaffResponseDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email ?? string.Empty,
                    IsActive = u.IsActive
                })
                .ToListAsync();

            return Ok(staff);
        }

        [HttpPost]
        public async Task<ActionResult<StaffResponseDto>> Create(CreateStaffDto dto)
        {
            var storeId = User.GetStoreId();
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();

            var existing = await _userManager.FindByEmailAsync(normalizedEmail);
            if (existing != null)
            {
                return BadRequest(new { message = "البريد الإلكتروني مستخدم مسبقاً." });
            }

            var user = new ApplicationUser
            {
                UserName = normalizedEmail,
                Email = normalizedEmail,
                FullName = dto.FullName.Trim(),
                StoreId = storeId,
                IsActive = true,
                IsEmailVerified = true,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            await _userManager.AddToRoleAsync(user, "Cashier");

            return Ok(new StaffResponseDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                IsActive = user.IsActive
            });
        }

        [HttpPatch("{id}/toggle-status")]
        public async Task<IActionResult> ToggleStatus(string id)
        {
            var storeId = User.GetStoreId();
            var currentUserId = User.GetUserId();

            if (id == currentUserId)
            {
                return BadRequest(new { message = "لا يمكنك إيقاف حسابك الخاص." });
            }

            var staffMember = await _userManager.Users
                .FirstOrDefaultAsync(u => u.Id == id && u.StoreId == storeId);

            if (staffMember == null)
            {
                return NotFound(new { message = "الموظف غير موجود." });
            }

            staffMember.IsActive = !staffMember.IsActive;
            var result = await _userManager.UpdateAsync(staffMember);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            return Ok(new
            {
                id = staffMember.Id,
                isActive = staffMember.IsActive,
                message = staffMember.IsActive ? "تم تفعيل حساب البائع." : "تم إيقاف حساب البائع."
            });
        }
    }
}
