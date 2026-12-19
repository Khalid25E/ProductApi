using System.ComponentModel.DataAnnotations;

namespace ProductsApi.DTOs
{
    public class StaffPermissionsDto
    {
        public bool CanGiveDiscount { get; set; } = false;
        public bool CanSellOnCredit { get; set; } = false;
        public bool CanManageProducts { get; set; } = false;
        public bool CanViewCostAndProfit { get; set; } = false;
        public bool CanViewAllInvoices { get; set; } = false;
    }

    public class StaffResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool CanGiveDiscount { get; set; }
        public bool CanSellOnCredit { get; set; }
        public bool CanManageProducts { get; set; }
        public bool CanViewCostAndProfit { get; set; }
        public bool CanViewAllInvoices { get; set; }
    }

    public class CreateStaffDto
    {
        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        public bool CanGiveDiscount { get; set; } = false;
        public bool CanSellOnCredit { get; set; } = false;
        public bool CanManageProducts { get; set; } = false;
        public bool CanViewCostAndProfit { get; set; } = false;
        public bool CanViewAllInvoices { get; set; } = false;
    }
}
