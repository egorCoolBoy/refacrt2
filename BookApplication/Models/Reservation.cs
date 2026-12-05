using BookApplication.Models;
using System.ComponentModel.DataAnnotations;

namespace BookApplication.Models
{
    public class Reservation
    {
        [Key]
        public Guid Id { get; set; }

        public Guid UserId { get; set; }
        public User User { get; set; } = default!;

        public Guid BookId { get; set; }
        public Book Book { get; set; } = default!;

        public Guid BranchId { get; set; }
        public Branch Branch { get; set; } = default!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        //null, пока статус WAITING
        public DateTime? ExpiresAt { get; set; }

        public ReservationStatus Status { get; set; } = ReservationStatus.WAITING;
    }
}

