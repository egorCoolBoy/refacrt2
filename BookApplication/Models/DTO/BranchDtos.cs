using System.ComponentModel.DataAnnotations;

namespace BookApplication.Models.DTO
{

    public record BranchDto(Guid Id, string Code, string Name);
    public record CreateBranchRequest([Required] string Code, [Required] string Name);
}
