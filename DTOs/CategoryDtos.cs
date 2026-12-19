using System.ComponentModel.DataAnnotations;

namespace ProductsApi.DTOs
{
    public class CategoryResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class CategoryUpsertDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;
    }
}
