namespace Cloudland.APM.DTO.Auth;

public class LoginRequestDTO
{
    public string ApplicationId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string SelectedRole { get; set; } = string.Empty;
    public string CaptchaToken { get; set; } = string.Empty;
    public string CaptchaInput { get; set; } = string.Empty;
}

