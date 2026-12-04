using Cloudland.APM.DTO.Auth;
using MediatR;

namespace Cloudland.APM.Microservices.Authentication.CQRS.Commands.Login;

public class LoginCommand(LoginRequestDTO model, string? ipAddress) : IRequest<LoginResult>
{
    public LoginRequestDTO Model { get; } = model;
    public string? IpAddress { get; } = ipAddress;
}

