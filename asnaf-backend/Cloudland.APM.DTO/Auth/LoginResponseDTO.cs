namespace Cloudland.APM.DTO.Auth;

public class LoginResponseDTO
{
    public string Token { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string[] Roles { get; set; } = [];
}

