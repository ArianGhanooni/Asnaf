namespace Cloudland.Asnaf.DTO;

public sealed class CreateUserUnionDTO
{
    public Guid UnionId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string NationalCode { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string RoleKey { get; set; } = string.Empty;
    public string RoleTitle { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
