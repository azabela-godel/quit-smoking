using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuitSmoking.Application.SmokingEvents;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Contracts.SmokingEvents;

namespace QuitSmoking.Api.Controllers;

[ApiController]
[Route("api/v1/smoking-events")]
[Authorize]
public sealed class SmokingEventsController : ControllerBase
{
    private readonly LogSmokingEventService logSmokingEventService;

    public SmokingEventsController(LogSmokingEventService logSmokingEventService)
    {
        this.logSmokingEventService = logSmokingEventService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(LogSmokingEventResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> LogEvent(
        [FromBody] LogSmokingEventRequest request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        
        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var result = await logSmokingEventService.LogAsync(
            new LogSmokingEventCommand(userId, request.EventTimeUtc, request.Count),
            cancellationToken);

        if (!result.Succeeded)
        {
            return BadRequest(new ErrorResponse(result.ErrorMessage ?? "Failed to log smoking event."));
        }

        var response = new LogSmokingEventResponse(
            result.EventId!.Value,
            result.EventTimeUtc!.Value,
            request.Count);

        return Created($"/api/v1/smoking-events/{response.Id}", response);
    }
}
