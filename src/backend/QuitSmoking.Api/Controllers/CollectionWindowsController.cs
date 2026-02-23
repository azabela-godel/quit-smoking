using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuitSmoking.Application.CollectionWindows;
using QuitSmoking.Contracts.CollectionWindows;
using QuitSmoking.Contracts.Common;

namespace QuitSmoking.Api.Controllers;

[ApiController]
[Route("api/v1/collection-windows")]
[Authorize]
public sealed class CollectionWindowsController : ControllerBase
{
    private readonly CreateCollectionWindowService createCollectionWindowService;
    private readonly GetCurrentCollectionWindowService getCurrentCollectionWindowService;

    public CollectionWindowsController(
        CreateCollectionWindowService createCollectionWindowService,
        GetCurrentCollectionWindowService getCurrentCollectionWindowService)
    {
        this.createCollectionWindowService = createCollectionWindowService;
        this.getCurrentCollectionWindowService = getCurrentCollectionWindowService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(CreateCollectionWindowResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCollectionWindow(
        [FromBody] CreateCollectionWindowRequest request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var result = await createCollectionWindowService.ExecuteAsync(
            new CreateCollectionWindowCommand(userId, request.StartDate, request.EndDate),
            cancellationToken);

        return result switch
        {
            CreateCollectionWindowResult.Success success => Created(
                $"/api/v1/collection-windows/{success.Id}",
                new CreateCollectionWindowResponse(
                    success.Id,
                    success.UserId,
                    success.StartDate,
                    success.EndDate,
                    success.CreatedAtUtc)),
            CreateCollectionWindowResult.Failure failure => BadRequest(new ErrorResponse(failure.ErrorMessage)),
            _ => throw new InvalidOperationException("Unexpected result type.")
        };
    }

    [HttpGet("current")]
    [ProducesResponseType(typeof(CollectionWindowResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrent(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var dto = await getCurrentCollectionWindowService.ExecuteAsync(userId, cancellationToken);

        if (dto is null)
        {
            return NotFound();
        }

        var response = new CollectionWindowResponse(
            dto.Id,
            dto.UserId,
            dto.StartDate,
            dto.EndDate,
            dto.CreatedAtUtc);

        return Ok(response);
    }
}
