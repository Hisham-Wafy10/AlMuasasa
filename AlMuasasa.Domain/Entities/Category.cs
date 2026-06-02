using AlMuasasa.Domain.Common;

namespace AlMuasasa.Domain.Entities
{
    /// <summary>
    /// Category entity for organizing products (supports 3-level hierarchy)
    /// </summary>
    public class Category : BaseEntity
    {
        public string Name { get; set; } = null!;
        public string? Description { get;  set; }
        public int? ParentCategoryId { get;  set; }
        public int Level { get;  set; }
        public string Path { get;  set; } = null!;


        // Navigation properties
        public virtual Category? ParentCategory { get; set; }
        public virtual ICollection<Category> SubCategories { get; set; } = new List<Category>();
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();


        private const int MaxLevel = 3;


       
    }


}
