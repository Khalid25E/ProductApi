using System.ComponentModel.DataAnnotations;

namespace ProductsApi.DTOs
{
    public class CreatePurchaseItemDto
    {
        public int? ProductId { get; set; }

        public string? ProductName { get; set; }

        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Range(0, double.MaxValue)]
        public decimal UnitCost { get; set; }
    }

    public class CreatePurchaseDto
    {
        [Required]
        public string SupplierName { get; set; } = string.Empty;

        public string? Notes { get; set; }

        [Required, MinLength(1)]
        public List<CreatePurchaseItemDto> Items { get; set; } = new();
    }

    public class PurchaseItemResponseDto
    {
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class PurchaseResponseDto
    {
        public int Id { get; set; }
        public string PurchaseNumber { get; set; } = string.Empty;
        public int StoreId { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<PurchaseItemResponseDto> Items { get; set; } = new();
    }
}
