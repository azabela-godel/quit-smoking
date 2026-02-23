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
    private readonly GetSmokingEventsService getSmokingEventsService;
    private readonly GetDailyStatisticsService getDailyStatisticsService;
    private readonly UpdateSmokingEventService updateSmokingEventService;
    private readonly DeleteSmokingEventService deleteSmokingEventService;

    public SmokingEventsController(
        LogSmokingEventService logSmokingEventService,
        GetSmokingEventsService getSmokingEventsService,
        GetDailyStatisticsService getDailyStatisticsService,
        UpdateSmokingEventService updateSmokingEventService,
        DeleteSmokingEventService deleteSmokingEventService)
    {
        this.logSmokingEventService = logSmokingEventService;
        this.getSmokingEventsService = getSmokingEventsService;
        this.getDailyStatisticsService = getDailyStatisticsService;
        this.updateSmokingEventService = updateSmokingEventService;
        this.deleteSmokingEventService = deleteSmokingEventService;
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

    [HttpGet]
    [ProducesResponseType(typeof(List<SmokingEventResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEvents(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        
        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var events = await getSmokingEventsService.GetEventsAsync(
            userId,
            from,
            to,
            cancellationToken);

        var response = events
            .Select(e => new SmokingEventResponse(e.Id, e.EventTimeUtc, e.Count))
            .OrderByDescending(e => e.EventTimeUtc)
            .ToList();

        return Ok(response);
    }

    [HttpGet("daily")]
    [ProducesResponseType(typeof(List<DailyStatisticResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetDailyStatistics(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        
        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        try
        {
            var stats = await getDailyStatisticsService.GetDailyStatsAsync(
                userId,
                from,
                to,
                cancellationToken);

            var response = stats
                .Select(s => new DailyStatisticResponse(s.Date, s.TotalCigarettes, s.EventCount))
                .ToList();

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(ex.Message));
        }
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateEvent(
        [FromRoute] Guid id,
        [FromBody] UpdateSmokingEventRequest request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        
        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var result = await updateSmokingEventService.UpdateAsync(
            new UpdateSmokingEventCommand(id, userId, request.EventTimeUtc, request.Count),
            cancellationToken);

        if (!result.Succeeded)
        {
            if (result.ErrorMessage?.Contains("not found") == true || result.ErrorMessage?.Contains("permission") == true)
            {
                return NotFound(new ErrorResponse(result.ErrorMessage));
            }
            return BadRequest(new ErrorResponse(result.ErrorMessage ?? "Failed to update smoking event."));
        }

        return Ok();
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteEvent(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        
        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var result = await deleteSmokingEventService.DeleteAsync(
            new DeleteSmokingEventCommand(id, userId),
            cancellationToken);

        if (!result.Succeeded)
        {
            return NotFound(new ErrorResponse(result.ErrorMessage ?? "Smoking event not found."));
        }

        return NoContent();
    }
}
