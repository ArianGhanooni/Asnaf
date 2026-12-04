namespace Cloudland.Asnaf.DTO;

public sealed class UpdateMyProfileDTO
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string NationalCode { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
}

