//using System.ComponentModel.DataAnnotations;

//namespace BookApplication.Models
//{
//    public class Book
//    {
//        [Key]
//        public Guid Id { get; set; }

//        [Required, MaxLength(500)]
//        public string Title { get; set; } = default!;

//        [MaxLength(20)]
//        public string? Isbn { get; set; }

//        public string? Description { get; set; }

//        public int? PublicationYear { get; set; }

//        public int TotalCopies { get; set; }

//        public int AvailableCopies { get; set; }

//        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

//        public ICollection<Author> Authors { get; set; } = new List<Author>();
//        public ICollection<Category> Categories { get; set; } = new List<Category>();
//        public ICollection<Loan> Loans { get; set; } = new List<Loan>();
//        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
//    }
//}

using BookApplication.Models;
using System.ComponentModel.DataAnnotations;

public class Book
{
    [Key] public Guid Id { get; set; }
    [Required, MaxLength(500)] public string Title { get; set; } = default!;
    [MaxLength(20)] public string? Isbn { get; set; }
    public string? Description { get; set; }
    public int? PublicationYear { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Author> Authors { get; set; } = new List<Author>();
    public ICollection<Category> Categories { get; set; } = new List<Category>();
    public ICollection<Loan> Loans { get; set; } = new List<Loan>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<BookStock> Stocks { get; set; } = new List<BookStock>();
}