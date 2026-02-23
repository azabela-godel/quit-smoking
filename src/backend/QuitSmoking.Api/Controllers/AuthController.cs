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

    public AuthController(RegisterUserService registerUserService)
    {
        this.registerUserService = registerUserService;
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
}
