using System.ComponentModel.DataAnnotations;

namespace BookApplication.Models.DTO
{
    public class AuthDtos
    {
    }

    public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required] string Name);

    public record LoginRequest(
        [Required, EmailAddress] string Email,
        [Required] string Password);

    public record UserPublicDto(
        Guid Id, string Email, string Name, string Role,
        bool IsActive, DateTime CreatedAt);

    public record LoginResponse(string Token, UserShortDto User);

    public record UserShortDto(Guid Id, string Email, string Name, string Role);
}
