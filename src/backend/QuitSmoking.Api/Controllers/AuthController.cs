using Microsoft.AspNetCore.Mvc;
using QuitSmoking.Application.Auth;
using QuitSmoking.Contracts.Auth;
using QuitSmoking.Contracts.Common;

namespace QuitSmoking.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly RegisterUserService registerUserService;
    private readonly LoginService loginService;
    private readonly RefreshTokenService refreshTokenService;

    public AuthController(
        RegisterUserService registerUserService,
        LoginService loginService,
        RefreshTokenService refreshTokenService)
    {
        this.registerUserService = registerUserService;
        this.loginService = loginService;
        this.refreshTokenService = refreshTokenService;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterUserRequest request, CancellationToken cancellationToken)
    {
        var result = await registerUserService.RegisterAsync(
            new RegisterUserCommand(request.Email, request.Password, request.TimeZone),
            cancellationToken);

        if (!result.Succeeded)
        {
            return result.Error switch
            {
                RegisterUserError.InvalidPassword => BadRequest(new ErrorResponse(result.ErrorMessage ?? "Invalid password.")),
                RegisterUserError.DuplicateEmail => Conflict(new ErrorResponse(result.ErrorMessage ?? "A user with this email already exists.")),
                _ => BadRequest(new ErrorResponse("Registration failed."))
            };
        }

        var response = new RegisterUserResponse(
            result.UserId!.Value,
            result.Email!,
            result.TimeZone!);

        return Created($"/api/v1/users/{response.UserId}", response);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await loginService.LoginAsync(
            new LoginCommand(request.Email, request.Password),
            cancellationToken);

        if (!result.Succeeded)
        {
            return Unauthorized(new ErrorResponse(result.ErrorMessage ?? "Invalid credentials."));
        }

        return Ok(new LoginResponse(result.AccessToken!, result.RefreshToken!));
    }

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(RefreshTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var result = await refreshTokenService.RefreshAsync(
            new RefreshTokenCommand(request.RefreshToken),
            cancellationToken);

        if (!result.Succeeded)
        {
            return Unauthorized(new ErrorResponse(result.ErrorMessage ?? "Invalid or expired refresh token."));
        }

        return Ok(new RefreshTokenResponse(result.AccessToken!, result.NewRefreshToken!));
    }
}
