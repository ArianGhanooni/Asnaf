using Cloudland.APM.DTO;

namespace Cloudland.Asnaf.DTO;

public sealed class UserProfileDTO : BaseDTO<Guid>
{
    public new Guid Id { get; set; }
    public Guid FusionUserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string NationalCode { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RoleKey { get; set; } = string.Empty;
    public string RoleTitle { get; set; } = string.Empty;
    public string OrganizationName { get; set; } = string.Empty;
    public Guid? UnionId { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; }
}

