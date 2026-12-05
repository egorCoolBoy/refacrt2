namespace BookApplication.Models;

public class BookStock
{
    public Guid BookId { get; set; }
    public Book Book { get; set; } = default!;

    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = default!;

    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
}