using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace ProductsApi.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public static string GetUserId(this ClaimsPrincipal user)
        {
            return user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? throw new UnauthorizedAccessException("تعذر تحديد هوية المستخدم من التوكن.");
        }

        public static int GetStoreId(this ClaimsPrincipal user)
        {
            var raw = user.FindFirstValue("storeId");
            if (string.IsNullOrWhiteSpace(raw) || !int.TryParse(raw, out var storeId) || storeId <= 0)
            {
                throw new UnauthorizedAccessException("تعذر تحديد المتجر من التوكن.");
            }
            return storeId;
        }

        public static string GetFullName(this ClaimsPrincipal user)
        {
            return user.FindFirstValue("fullName")
                ?? user.FindFirstValue(ClaimTypes.Email)
                ?? string.Empty;
        }

        public static bool IsOwner(this ClaimsPrincipal user)
        {
            return user.IsInRole("Owner");
        }
    }
}
