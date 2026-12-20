using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public decimal CostPrice { get; set; } = 0;

        public int StockQuantity { get; set; } = 0;

        public int MinStockAlert { get; set; } = 5;

        public string? Barcode { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public string? UnitName { get; set; } = "حبة";

        public string? SecondaryUnitName { get; set; }

        public int? SecondaryUnitFactor { get; set; }

        public decimal? SecondaryUnitPrice { get; set; }

        public int? CategoryId { get; set; }

        public Category? Category { get; set; }

        public int StoreId { get; set; }

        public Store? Store { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
