using System.ComponentModel.DataAnnotations;

namespace ProductsApi.DTOs
{
    public class ProductResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal? CostPrice { get; set; }
        public int StockQuantity { get; set; }
        public int MinStockAlert { get; set; }
        public string? Barcode { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public bool IsExpired { get; set; }
        public bool IsExpiringSoon { get; set; }
        public string? UnitName { get; set; }
        public string? SecondaryUnitName { get; set; }
        public int? SecondaryUnitFactor { get; set; }
        public decimal? SecondaryUnitPrice { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public int StoreId { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class ProductUpsertDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue)]
        public decimal CostPrice { get; set; } = 0;

        [Range(0, int.MaxValue)]
        public int StockQuantity { get; set; } = 0;

        [Range(0, int.MaxValue)]
        public int MinStockAlert { get; set; } = 5;

        public string? Barcode { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public string? UnitName { get; set; } = "حبة";

        public string? SecondaryUnitName { get; set; }

        public int? SecondaryUnitFactor { get; set; }

        [Range(0, double.MaxValue)]
        public decimal? SecondaryUnitPrice { get; set; }

        public int? CategoryId { get; set; }
    }
}
