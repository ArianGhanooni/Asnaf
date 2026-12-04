using Cloudland.APM.DTO;

namespace Cloudland.Asnaf.DTO;

public sealed class UserUnionDTO : BaseDTO<Guid>
{
    public new Guid Id { get; set; }
    public Guid UnionId { get; set; }
    public string UnionName { get; set; } = string.Empty;
    public string UnionCategoryTitle { get; set; } = string.Empty;
    public Guid BaseProfileId { get; set; }
    public Guid FusionUserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string NationalCode { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string RoleKey { get; set; } = string.Empty;
    public string RoleTitle { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsAllUnions { get; set; }
}
