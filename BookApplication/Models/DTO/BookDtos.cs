using System.ComponentModel.DataAnnotations;

public record BranchShortDto(Guid BranchId, int TotalCopies, int AvailableCopies);

public record BookDto(
    Guid Id, string Title, string? Isbn, string? Description, int? PublicationYear,
    int TotalCopies,          // сумма по всем филиалам
    int AvailableCopies,      // сумма по всем филиалам
    List<AuthorShortDto> Authors,
    List<CategoryShortDto> Categories,
    List<BranchShortDto> Branches);

public record CreateBookRequest(
    string? Isbn, string? Title, string? Description, int? PublicationYear,
    [Range(1, int.MaxValue)] int TotalCopies,
    List<Guid>? AuthorIds, List<Guid>? CategoryIds,
    Guid? BranchId);

public record UpdateBookRequest(
    [Required] string Title, string? Description, int? PublicationYear,
    [Range(0, int.MaxValue)] int TotalCopies,
    List<Guid>? AuthorIds, List<Guid>? CategoryIds,
    Guid? BranchId);

public record BookShortDto([Required] string Title, string? Description, int? PublicationYear)