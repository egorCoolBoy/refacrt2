namespace BookApplication.Models.DTO
{
    public class ReservationDtos
    {
    }

    public record CreateReservationRequest(Guid BookId, Guid? BranchId = null);
    public record ReservationDto(
        Guid Id, Guid BookId, Guid UserId, Guid BranchId,
        DateTime CreatedAt, DateTime? ExpiresAt, string Status);
}
