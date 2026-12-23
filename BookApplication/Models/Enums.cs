namespace BookApplication.Models
{
    public class Enums
    {
    }

    public enum UserRole { READER, LIBRARIAN }
    public enum LoanStatus { ACTIVE, RETURNED }
    public enum ReservationStatus { WAITING, READY, FULFILLED, CANCELLED, EXPIRED }

    public enum CancellationResult
    {
        Cancelled,
        CopyReleased,
        AlreadyFulfilled,
        NotActive
    }
}
