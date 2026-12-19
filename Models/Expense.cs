using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class Expense
    {
        public int Id { get; set; }

        public int StoreId { get; set; }

        public Store? Store { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Category { get; set; } = "عام";

        public decimal Amount { get; set; }

        public string? Notes { get; set; }

        public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
