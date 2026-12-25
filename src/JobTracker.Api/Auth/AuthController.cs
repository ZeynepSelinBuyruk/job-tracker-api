using JobTracker.Api.Domain;
using JobTracker.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JobTracker.Api.Auth;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[EnableRateLimiting(RateLimiting.AuthPolicy)]
public class AuthController(
    UserManager<AppUser> users,
    TokenService tokens,
    DemoService demo,
    ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var user = new AppUser { UserName = request.Email, Email = request.Email };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            // The e-mail is also the user name, so Identity reports a taken address twice.
            foreach (var error in result.Errors.Where(e => e.Code != nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return ValidationProblem();
        }

        return StatusCode(StatusCodes.Status201Created, await tokens.IssueAsync(user.Id, ct));
    }

    [HttpPost("login")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return InvalidCredentials();
        }

        if (await users.IsLockedOutAsync(user))
        {
            logger.LogWarning("Login attempt on locked account {UserId}", user.Id);
            return InvalidCredentials();
        }

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            logger.LogWarning("Failed login for user {UserId}", user.Id);
            return InvalidCredentials();
        }

        await users.ResetAccessFailedCountAsync(user);
        return Ok(await tokens.IssueAsync(user.Id, ct));
    }

    /// <summary>Signs the visitor in to a new temporary account that already has sample applications.</summary>
    [HttpPost("demo")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> StartDemo(CancellationToken ct)
    {
        var userId = await demo.CreateAccountAsync(ct);
        return StatusCode(StatusCodes.Status201Created, await tokens.IssueAsync(userId, ct));
    }

    [HttpPost("refresh")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(RefreshRequest request, CancellationToken ct)
    {
        var response = await tokens.RefreshAsync(request.RefreshToken, ct);
        return response is null
            ? Problem(statusCode: StatusCodes.Status401Unauthorized, title: "The refresh token is not valid.")
            : Ok(response);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken ct)
    {
        await tokens.RevokeAsync(request.RefreshToken, ct);
        return NoContent();
    }

    // One message for every failure, so a caller cannot tell a wrong password from a locked account.
    private ObjectResult InvalidCredentials() =>
        Problem(statusCode: StatusCodes.Status401Unauthorized, title: "The e-mail or password is incorrect.");
}
