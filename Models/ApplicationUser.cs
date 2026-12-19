using Microsoft.AspNetCore.Identity;

namespace ProductsApi.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;

        public int StoreId { get; set; }

        public Store? Store { get; set; }

        public bool IsActive { get; set; } = true;

        public bool IsEmailVerified { get; set; } = false;
    }
}
