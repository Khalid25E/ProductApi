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
                    IsActive = u.IsActive,
                    CanGiveDiscount = u.CanGiveDiscount,
                    CanSellOnCredit = u.CanSellOnCredit,
                    CanManageProducts = u.CanManageProducts,
                    CanViewCostAndProfit = u.CanViewCostAndProfit,
                    CanViewAllInvoices = u.CanViewAllInvoices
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
                EmailConfirmed = true,
                CanGiveDiscount = dto.CanGiveDiscount,
                CanSellOnCredit = dto.CanSellOnCredit,
                CanManageProducts = dto.CanManageProducts,
                CanViewCostAndProfit = dto.CanViewCostAndProfit,
                CanViewAllInvoices = dto.CanViewAllInvoices
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            await _userManager.AddToRoleAsync(user, "Cashier");

            return Ok(MapToDto(user));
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

        [HttpPut("{id}/permissions")]
        public async Task<ActionResult<StaffResponseDto>> UpdatePermissions(string id, StaffPermissionsDto dto)
        {
            var storeId = User.GetStoreId();
            var currentUserId = User.GetUserId();

            if (id == currentUserId)
            {
                return BadRequest(new { message = "لا يمكن تعديل صلاحيات صاحب المتجر." });
            }

            var staffMember = await _userManager.Users
                .FirstOrDefaultAsync(u => u.Id == id && u.StoreId == storeId);

            if (staffMember == null)
            {
                return NotFound(new { message = "الموظف غير موجود." });
            }

            staffMember.CanGiveDiscount = dto.CanGiveDiscount;
            staffMember.CanSellOnCredit = dto.CanSellOnCredit;
            staffMember.CanManageProducts = dto.CanManageProducts;
            staffMember.CanViewCostAndProfit = dto.CanViewCostAndProfit;
            staffMember.CanViewAllInvoices = dto.CanViewAllInvoices;

            var result = await _userManager.UpdateAsync(staffMember);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            return Ok(MapToDto(staffMember));
        }

        private static StaffResponseDto MapToDto(ApplicationUser u)
        {
            return new StaffResponseDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                IsActive = u.IsActive,
                CanGiveDiscount = u.CanGiveDiscount,
                CanSellOnCredit = u.CanSellOnCredit,
                CanManageProducts = u.CanManageProducts,
                CanViewCostAndProfit = u.CanViewCostAndProfit,
                CanViewAllInvoices = u.CanViewAllInvoices
            };
        }
    }
}
