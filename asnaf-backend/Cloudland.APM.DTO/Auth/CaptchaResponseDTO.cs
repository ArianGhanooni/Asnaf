namespace Cloudland.APM.DTO.Auth;

public class CaptchaResponseDTO
{
    public string CaptchaToken { get; set; } = string.Empty;
    public string CaptchaImageBase64 { get; set; } = string.Empty;
}

