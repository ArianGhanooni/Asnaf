using System.Net;
using Asp.Versioning;
using io.fusionauth;
using io.fusionauth.domain.api.user;
using io.fusionauth.domain.search;
using Cloudland.APM.DTO;
using Cloudland.APM.DTO.Auth;
using Cloudland.APM.Microservices.Authentication.CQRS.Commands.Login;
using Cloudland.APM.Microservices.Authentication.Services;
using Cloudland.APM.Models.Auth;
using Cloudland.APM.Models.JWT;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LoginRequest = io.fusionauth.domain.api.LoginRequest;

namespace Cloudland.APM.Microservices.Authentication.Controllers;

[ApiVersion("1.0")]
[Route("api/v1/[controller]")]
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Authorize]
public class AuthController(
    IJwtService jwtService,
    IFusionAuthAsyncClient fusionClient,
    IUserManagementService userManagementService,
    IConfiguration configuration,
    IMediator mediator) : ControllerBase
{
    [HttpPost("Authenticate")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponseDTO), (int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.Unauthorized)]
    [ProducesResponseType((int)HttpStatusCode.Forbidden)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> Authenticate([FromBody] LoginRequestDTO model)
    {
        var ip = HttpContext.GetServerVariable("X-Forwarded-For") ??
                 HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await mediator.Send(new LoginCommand(model, ip));

        if (!result.Succeeded)
        {
            return StatusCode((int)result.StatusCode, new { message = result.ErrorMessage, details = result.ExtraDetails });
        }

        return Ok(result.Data);
    }

    [HttpPost("AuthenticateWithTwoFactor")]
    [AllowAnonymous]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.Unauthorized)]
    public async Task<IActionResult> AuthenticateWithTwoFactor(TwoFactorLoginDTO model)
    {
        if (HttpContext.Connection.RemoteIpAddress == null)
            return BadRequest(new { model = ModelState, message = "نام کاربری و یا کلمه عبور اشتباه می باشد" });

        if (model.applicationId == Guid.Empty)
            return BadRequest(new { message = "Application ID ارسالی معتبر نمی‌باشد." });

        var tenantIdSetting = configuration["FusionAuth:TenantId"];
        if (Guid.TryParse(tenantIdSetting, out var expectedTenantId))
        {
            var appResponse = await fusionClient.RetrieveApplicationAsync(model.applicationId);
            if (!appResponse.WasSuccessful() || appResponse.successResponse?.application == null)
            {
                return BadRequest(new { message = "برنامه (Application) مورد نظر یافت نشد." });
            }

            var app = appResponse.successResponse.application;
            if (app.tenantId != expectedTenantId)
            {
                return BadRequest(new { message = "برنامه (Application ID) مشخص شده متعلق به این سازمان (Tenant) نمی‌باشد." });
            }

            if (app.active != true)
            {
                return BadRequest(new { message = "برنامه (Application) مورد نظر غیرفعال است." });
            }
        }

        model.ipAddress = HttpContext.GetServerVariable("X-Forwarded-For") ??
                          HttpContext.Connection.RemoteIpAddress?.ToString();
        var clientResponse = await userManagementService.LoginWithTwoFactor(model);
        if (clientResponse == null) return BadRequest();
        
        var accessToken = jwtService.GenerateSecurityToken(new LoginModel
        {
            applicationId = model.applicationId.ToString(),
            userName = clientResponse.user.username,
            roles = clientResponse.user.registrations
                .First(q => q.applicationId == model.applicationId).roles.ToArray()
        }, clientResponse.user);
        var refreshToken = jwtService.GenerateRefreshToken();

        // Set the refresh token as an HttpOnly cookie
        Response.Cookies.Append("refreshToken", refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(7)
        });

        var userInfo = new
        {
            userName = clientResponse.user.username,
            token = accessToken, // Access token is returned in the response body
            fullUserInfo = clientResponse.user,
            roles = clientResponse.user.registrations
                .First(q => q.applicationId == model.applicationId).roles.ToArray(),
            statusCode = 202
        };
        return Ok(userInfo);
    }

    [HttpPost("refresh")]
    public IActionResult Refresh([FromBody] TokenRequest request)
    {
        if (request.LoginInfo == null) return BadRequest();
        
        // Retrieve the refresh token from HttpOnly cookie
        if (!Request.Cookies.TryGetValue("refreshToken", out _))
        {
            return Unauthorized("Invalid refresh token.");
        }

        var newAccessToken = jwtService.GenerateSecurityToken(request.LoginInfo, request.User);
        var newRefreshToken = jwtService.GenerateRefreshToken();
        
        // Set the new refresh token as an HttpOnly cookie
        Response.Cookies.Append("refreshToken", newRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(7)
        });

        return Ok(new { AccessToken = newAccessToken }); // Only return the new access token
    }

    [HttpPost("RenewToken")]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.Unauthorized)]
    public async Task<IActionResult> RenewToken()
    {
        var username = User.Identity?.Name ??
                       User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ??
                       User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Name)?.Value;

        var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.Sid)?.Value ??
                        User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value;

        if (string.IsNullOrWhiteSpace(username))
        {
            return Unauthorized(new { message = "توکن احراز هویت نامعتبر است." });
        }

        io.fusionauth.domain.User? fuUser = null;
        if (!string.IsNullOrWhiteSpace(userIdStr) && Guid.TryParse(userIdStr, out var userId))
        {
            var userResp = await fusionClient.RetrieveUserAsync(userId);
            if (userResp.WasSuccessful() && userResp.successResponse?.user != null)
            {
                fuUser = userResp.successResponse.user;
            }
        }

        if (fuUser == null)
        {
            var searchResp = await fusionClient.RetrieveUserByLoginIdAsync(username);
            if (searchResp.WasSuccessful() && searchResp.successResponse?.user != null)
            {
                fuUser = searchResp.successResponse.user;
            }
        }

        if (fuUser != null && fuUser.active == false)
        {
            return Unauthorized(new { message = "حساب کاربری غیرفعال است." });
        }

        var roles = User.FindAll(System.Security.Claims.ClaimTypes.Role)
            .Select(c => c.Value)
            .Distinct()
            .ToArray();

        var loginModel = new LoginModel
        {
            userName = username,
            roles = roles
        };

        var newAccessToken = jwtService.GenerateSecurityToken(loginModel, fuUser);
        var fullName = $"{fuUser?.firstName} {fuUser?.lastName}".Trim();
        if (string.IsNullOrWhiteSpace(fullName))
        {
            fullName = fuUser?.fullName ?? username;
        }

        return Ok(new
        {
            token = newAccessToken,
            userName = username,
            fullName,
            role = roles.FirstOrDefault() ?? "room",
            roles
        });
    }

    [HttpPost("ChangePasswordRequired")]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [AllowAnonymous]
    public virtual async Task<IActionResult> ChangePasswordRequired(PasswordRequestRequired request)
    {
        return Ok(await userManagementService.ChangePassword(request.id, request.changePasswordId,
            request.currentPassword, request.password));
    }

    [HttpGet("ListOfUsers")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> Get()
    {
        var result = await fusionClient.SearchUsersByQueryAsync(new SearchRequest
        {
            search = new UserSearchCriteria
            {
                accurateTotal = true,
                queryString = "*",
                startRow = 0,
                numberOfResults = 1500
            }
        });
        if (result.WasSuccessful())
            return Ok(result.successResponse.users);
        return BadRequest();
    }

    [HttpGet("ListOfUsers/{numberOfResults:int}")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public async Task<IActionResult> ListOfUsers(int numberOfResults)
    {
        var result = await fusionClient.SearchUsersByQueryAsync(new SearchRequest
        {
            search = new UserSearchCriteria
            {
                accurateTotal = true,
                queryString = "*",
                startRow = 0,
                numberOfResults = numberOfResults + 1
            }
        });
        if (result.WasSuccessful())
            return Ok(result.successResponse.users);

        return BadRequest();
    }
    
    [HttpPost("VerifySecurityQuestions")]
    [AllowAnonymous]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    [ProducesResponseType((int)HttpStatusCode.InternalServerError)]
    public virtual async Task<IActionResult> VerifySecurityQuestions([FromBody]UserSecurityQuestionsDTO questions)
    {
        var verificationResult = await userManagementService.VerifySecurityQuestions(questions);
        if (!verificationResult)
            return BadRequest("پاسخ سوالات درست نمی باشد.");

        var forgetPassword = await fusionClient.ForgotPasswordAsync(new ForgotPasswordRequest()
        {
            loginId = questions.Email,
            sendForgotPasswordEmail = false,
        });

        if (!forgetPassword.WasSuccessful())
            return  StatusCode(500, "An unexpected error occurred");
            
        return Ok(forgetPassword.successResponse.changePasswordId);
    }
    
    [HttpPost("ChangePassword/{changePasswordId}")]
    [AllowAnonymous]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.BadRequest)]
    public virtual async Task<IActionResult> ChangePasswordForLogin([FromRoute]string changePasswordId
        ,[FromQuery]string password,[FromQuery]string email)
    {
        var result = await userManagementService.ChangePasswordForLogin(changePasswordId, password, email);
        return Ok(result);
    }
    

    [HttpPost("Logout")]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.Unauthorized)]
    public async Task<IActionResult> Logout(string refreshToken)
    {
        // Clear the refresh token cookie on logout
        Response.Cookies.Delete("refreshToken"); 
        var result = await fusionClient.LogoutAsync(true, refreshToken);
        return Ok(result);
    }

    [HttpGet("me/{userId:guid}")]
    [ProducesResponseType((int)HttpStatusCode.OK)]
    [ProducesResponseType((int)HttpStatusCode.Unauthorized)]
    public async Task<IActionResult> Me(Guid userId)
    {
        return Ok(await userManagementService.GetUsersByIds([userId]));
    }

    [HttpGet("Roles")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<ApplicationRoleDTO>), (int)HttpStatusCode.OK)]
    public async Task<IActionResult> GetRoles([FromQuery] Guid? applicationId)
    {
        var targetAppId = applicationId;
        if (!targetAppId.HasValue || targetAppId == Guid.Empty)
        {
            var confAppId = configuration["FusionAuth:AsnafApplicationId"];
            if (Guid.TryParse(confAppId, out var parsedAppId))
            {
                targetAppId = parsedAppId;
            }
        }

        if (!targetAppId.HasValue || targetAppId == Guid.Empty)
        {
            return BadRequest(new { message = "شناسه اپلیکیشن (ApplicationId) مشخص نشده است." });
        }

        var appResponse = await fusionClient.RetrieveApplicationAsync(targetAppId.Value);
        if (!appResponse.WasSuccessful() || appResponse.successResponse?.application == null)
        {
            return BadRequest(new { message = "اپلیکیشن مورد نظر در FusionAuth یافت نشد." });
        }

        var roles = appResponse.successResponse.application.roles?
            .Select(r => new ApplicationRoleDTO
            {
                Id = r.id ?? Guid.Empty,
                Name = r.name ?? string.Empty,
                Description = r.description ?? r.name ?? string.Empty,
                IsDefault = r.isDefault == true
            })
            .ToList() ?? [];

        return Ok(roles);
    }
}