using System.ComponentModel.DataAnnotations;

namespace ProductsApi.DTOs
{
    public class StoreResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class UpdateStoreDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Currency { get; set; } = string.Empty;
    }
}
