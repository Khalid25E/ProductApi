using System.ComponentModel.DataAnnotations;

namespace ProductsApi.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public int StoreId { get; set; }

        public Store? Store { get; set; }
    }
}
