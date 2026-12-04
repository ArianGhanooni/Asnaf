using Cloudland.APM.DTO.Auth;
using DNTCaptcha.Core;
using MediatR;

namespace Cloudland.APM.Microservices.Authentication.CQRS.Queries.Captcha;

public class GenerateCaptchaQueryHandler(
    ICaptchaImageProvider captchaImageProvider,
    ICaptchaCryptoProvider captchaCryptoProvider) : IRequestHandler<GenerateCaptchaQuery, CaptchaResponseDTO>
{
    public Task<CaptchaResponseDTO> Handle(GenerateCaptchaQuery request, CancellationToken cancellationToken)
    {
        // 4-digit random number (between 1000 and 9999)
        var randomDigits = Random.Shared.Next(1000, 9999).ToString();
        var token = captchaCryptoProvider.Encrypt(randomDigits);

        var imgBytes = captchaImageProvider.DrawCaptcha(
            randomDigits,
            "#0f172a",
            "#ffffff",
            30f,
            "DejaVu Sans");

        var base64 = $"data:image/png;base64,{Convert.ToBase64String(imgBytes)}";

        var response = new CaptchaResponseDTO
        {
            CaptchaToken = token,
            CaptchaImageBase64 = base64
        };

        return Task.FromResult(response);
    }
}
