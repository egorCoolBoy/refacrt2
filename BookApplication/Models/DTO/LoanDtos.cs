namespace BookApplication.Models.DTO
{
    public class LoanDtos
    {
    }

    public record CreateLoanRequest(Guid BookId);

    public record LoanDto(
        Guid Id, Guid BookId, Guid UserId,
        DateTime BorrowedAt, DateTime DueAt,
        DateTime? ReturnedAt, string Status);

    public record ReturnLoanDto(
        Guid Id, Guid BookId, Guid UserId,
        string Status, DateTime? ReturnedAt);

    //GET /api/users/{id}/loans
    public record LoanWithBookDto(
        Guid Id,
        BookShortDto Book,
        DateTime BorrowedAt, DateTime DueAt,
        DateTime? ReturnedAt, string Status, bool IsOverdue);

    public record BookShortDto(Guid Id, string Title);
}
