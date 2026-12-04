using System.ComponentModel.DataAnnotations;

namespace BookApplication.Models
{
    public class Category
    {
        [Key]
        public Guid Id { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; } = default!;

        public ICollection<Book> Books { get; set; } = new List<Book>();
    }
}
