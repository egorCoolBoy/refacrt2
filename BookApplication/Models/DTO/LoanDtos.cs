public record CreateLoanRequest(Guid BookId, Guid? BranchId = null);

public record LoanDto(
    Guid Id, Guid BookId, Guid UserId, Guid BranchId,
    DateTime BorrowedAt, DateTime DueAt, DateTime? ReturnedAt, string Status);

public record ReturnLoanDto(
    Guid Id, Guid BookId, Guid UserId, Guid BranchId,
    string Status, DateTime? ReturnedAt);

public record LoanWithBookDto(
    Guid Id, BookShortDto Book, Guid BranchId,
    DateTime BorrowedAt, DateTime DueAt, DateTime? ReturnedAt,
    string Status, bool IsOverdue);