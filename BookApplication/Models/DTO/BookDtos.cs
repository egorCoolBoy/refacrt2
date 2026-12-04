using System.ComponentModel.DataAnnotations;

namespace BookApplication.Models.DTO
{
    public record AuthorShortDto(Guid Id, string Name);
    public record CategoryShortDto(Guid Id, string Name);

    public record BookDto(
        Guid Id,
        string Title,
        string? Isbn,
        string? Description,
        int? PublicationYear,
        int TotalCopies,
        int AvailableCopies,
        List<AuthorShortDto> Authors,
        List<CategoryShortDto> Categories);

    public record PagedResult<T>(List<T> Items, int Total, int Page, int Limit);

    //POST /api/books
    public record CreateBookRequest(
        string? Isbn,
        string? Title,
        string? Description,
        int? PublicationYear,
        [Range(1, int.MaxValue)] int TotalCopies,
        List<Guid>? AuthorIds,
        List<Guid>? CategoryIds);

    //PUT /api/books/{id}
    public record UpdateBookRequest(
        [Required] string Title,
        string? Description,
        int? PublicationYear,
        [Range(0, int.MaxValue)] int TotalCopies,
        List<Guid>? AuthorIds,
        List<Guid>? CategoryIds);

    //query для GET /api/books
    public record BookQuery(
        string? Search,
        string? Isbn,
        Guid? CategoryId,
        Guid? AuthorId,
        bool? Available,
        int Page = 1,
        int Limit = 20);
}
