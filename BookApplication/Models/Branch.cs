using System.ComponentModel.DataAnnotations;

namespace BookApplication.Models
{
    public class Branch
    {
        [Key]
        public Guid Id { get; set; }

        [Required, MaxLength(50)]
        public string Code { get; set; } = default!;

        [Required, MaxLength(200)]
        public string Name { get; set; } = default!;

        public ICollection<BookStock> Stocks { get; set; } = new List<BookStock>();
    }
}

