using FamilyAlert.Api.Extensions;
using FamilyAlert.Api.Services.Interfaces;
using FamilyAlert.Entities.Data;
using FamilyAlert.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FamilyAlert.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService auth, IPasswordService passwords, ISessionService sessions) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.Authentication)]
    [ProducesResponseType<ApiResponse<SignInDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
        => (await auth.LoginAsync(request, ct)).ToResult();

    [HttpPost("verify-device")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.Authentication)]
    [ProducesResponseType<ApiResponse<SignInDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyDevice(VerifyDeviceRequest request, CancellationToken ct)
        => (await auth.VerifyDeviceAsync(request, ct)).ToResult();

    [HttpPost("activate")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.Authentication)]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Activate(SetPasswordRequest request, CancellationToken ct)
        => (await passwords.SetFromLinkAsync(request, AccountTokenPurpose.Activation, ct)).ToResult();

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.Authentication)]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResetPassword(SetPasswordRequest request, CancellationToken ct)
        => (await passwords.SetFromLinkAsync(request, AccountTokenPurpose.PasswordReset, ct)).ToResult();

    /// <summary>Même réponse que l'adresse ait un compte ou non.</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.Authentication)]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public IActionResult ForgotPassword(ForgotPasswordRequest request, [FromServices] PasswordResetQueue queue)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(queue);
        queue.Enqueue(request.Email);
        return ApiResponse.Ok().ToResult();
    }

    [HttpPost("refresh")]
    [ProducesResponseType<ApiResponse<SessionDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(CancellationToken ct)
        => await sessions.RefreshAsync(ct) is { } session
            ? ApiResponse<SessionDto>.Ok(session).ToResult()
            : Unauthorized(ApiResponse.Fail(AuthErrorCodes.Unauthenticated));

    [HttpPost("logout")]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await auth.LogoutAsync(ct);
        return ApiResponse.Ok().ToResult();
    }
}
