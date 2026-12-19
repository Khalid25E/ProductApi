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

        // صلاحيات البائع المرنة (تكون true تلقائياً للـ Owner و false افتراضياً للـ Cashier)
        public bool CanGiveDiscount { get; set; } = false;

        public bool CanSellOnCredit { get; set; } = false;

        public bool CanManageProducts { get; set; } = false;

        public bool CanViewCostAndProfit { get; set; } = false;

        public bool CanViewAllInvoices { get; set; } = false;
    }
}
