namespace BookApplication.Models.DTO
{
    public class ReservationDtos
    {
    }

    public record CreateReservationRequest(Guid BookId);

    public record ReservationDto(
        Guid Id, Guid BookId, Guid UserId,
        DateTime CreatedAt, DateTime? ExpiresAt, string Status);
}
