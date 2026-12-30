using Authentication.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Authentication.Api;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting(RateLimitPolicy)]
[Route("api/auth")]
public sealed class AuthController(
    IAuthService auth,
    IPasswordResetService passwordResets,
    IPasswordResetSender resetSender,
    PasswordResetQueue resetQueue) : ControllerBase
{
    public const string RateLimitPolicy = "auth";

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken) =>
        Ok(await auth.RegisterAsync(request, cancellationToken));

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await auth.LoginAsync(request, cancellationToken);
        return response is null ? Unauthorized() : Ok(response);
    }

    [HttpPost("forgot-password")]
    public IActionResult ForgotPassword(ForgotPasswordRequest request)
    {
        if (!resetSender.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "Password reset email is not set up. Contact the administrator." });

        resetQueue.Enqueue(request.Email);
        return Accepted();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken) =>
        await passwordResets.ResetAsync(request, cancellationToken)
            ? NoContent()
            : BadRequest(new { message = "This link has expired or was already used. Request a new one." });
}
