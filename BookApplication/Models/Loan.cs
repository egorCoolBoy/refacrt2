using BookApplication.Models;
using System.ComponentModel.DataAnnotations;

namespace BookApplication.Models
{
    public class Loan
    {
        [Key]
        public Guid Id { get; set; }

        public Guid UserId { get; set; }
        public User User { get; set; } = default!;

        public Guid BookId { get; set; }
        public Book Book { get; set; } = default!;
        public Guid BranchId { get; set; }
        public Branch Branch { get; set; } = default!;
        public DateTime BorrowedAt { get; set; } = DateTime.UtcNow;
        public DateTime DueAt { get; set; }
        public DateTime? ReturnedAt { get; set; }

        public LoanStatus Status { get; set; } = LoanStatus.ACTIVE;
    }
}
