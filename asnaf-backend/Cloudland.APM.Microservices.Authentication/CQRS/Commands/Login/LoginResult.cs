using System.Net;
using Cloudland.APM.DTO.Auth;

namespace Cloudland.APM.Microservices.Authentication.CQRS.Commands.Login;

public class LoginResult
{
    public bool Succeeded { get; set; }
    public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;
    public string? ErrorMessage { get; set; }
    public LoginResponseDTO? Data { get; set; }
    public object? ExtraDetails { get; set; }

    public static LoginResult Success(LoginResponseDTO data) =>
        new() { Succeeded = true, StatusCode = HttpStatusCode.OK, Data = data };

    public static LoginResult Fail(HttpStatusCode statusCode, string errorMessage, object? extra = null) =>
        new() { Succeeded = false, StatusCode = statusCode, ErrorMessage = errorMessage, ExtraDetails = extra };
}

