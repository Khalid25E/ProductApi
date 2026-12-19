using System.ComponentModel.DataAnnotations;

namespace ProductsApi.DTOs
{
    public class CreateExpenseDto
    {
        [Required]
        public string Title { get; set; } = string.Empty;

        public string Category { get; set; } = "عام";

        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        public string? Notes { get; set; }

        public DateTime? ExpenseDate { get; set; }
    }

    public class ExpenseResponseDto
    {
        public int Id { get; set; }
        public int StoreId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? Notes { get; set; }
        public DateTime ExpenseDate { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
