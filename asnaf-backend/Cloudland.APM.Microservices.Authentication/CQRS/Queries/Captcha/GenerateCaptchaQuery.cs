using Cloudland.APM.DTO.Auth;
using MediatR;

namespace Cloudland.APM.Microservices.Authentication.CQRS.Queries.Captcha;

public class GenerateCaptchaQuery : IRequest<CaptchaResponseDTO>
{
}

