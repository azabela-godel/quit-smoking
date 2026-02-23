using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuitSmoking.Application.QuitWindows;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Contracts.QuitWindows;

namespace QuitSmoking.Api.Controllers;

[ApiController]
[Route("api/v1/quit-windows")]
[Authorize]
public sealed class QuitWindowsController : ControllerBase
{
    private readonly CreateQuitWindowService createQuitWindowService;
    private readonly GetCurrentQuitWindowService getCurrentQuitWindowService;

    public QuitWindowsController(
        CreateQuitWindowService createQuitWindowService,
        GetCurrentQuitWindowService getCurrentQuitWindowService)
    {
        this.createQuitWindowService = createQuitWindowService;
        this.getCurrentQuitWindowService = getCurrentQuitWindowService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(CreateQuitWindowResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateQuitWindow(
        [FromBody] CreateQuitWindowRequest request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var result = await createQuitWindowService.ExecuteAsync(
            new CreateQuitWindowCommand(userId, request.StartDate, request.EndDate),
            cancellationToken);

        return result switch
        {
            CreateQuitWindowResult.Success success => Created(
                $"/api/v1/quit-windows/{success.Id}",
                new CreateQuitWindowResponse(
                    success.Id,
                    success.UserId,
                    success.StartDate,
                    success.EndDate,
                    success.CreatedAtUtc)),
            CreateQuitWindowResult.Failure failure => BadRequest(new ErrorResponse(failure.ErrorMessage)),
            _ => throw new InvalidOperationException("Unexpected result type.")
        };
    }

    [HttpGet("current")]
    [ProducesResponseType(typeof(QuitWindowResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrent(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var dto = await getCurrentQuitWindowService.ExecuteAsync(userId, cancellationToken);

        if (dto is null)
        {
            return NotFound();
        }

        var response = new QuitWindowResponse(
            dto.Id,
            dto.UserId,
            dto.StartDate,
            dto.EndDate,
            dto.CreatedAtUtc);

        return Ok(response);
    }
}
