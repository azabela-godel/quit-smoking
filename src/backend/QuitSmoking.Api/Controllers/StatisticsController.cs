using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuitSmoking.Application.Statistics;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Contracts.Statistics;

namespace QuitSmoking.Api.Controllers;

[ApiController]
[Route("api/v1/statistics")]
[Authorize]
public sealed class StatisticsController : ControllerBase
{
    private readonly SmokingStatisticsService smokingStatisticsService;

    public StatisticsController(SmokingStatisticsService smokingStatisticsService)
    {
        this.smokingStatisticsService = smokingStatisticsService;
    }

    [HttpGet("smoking")]
    [ProducesResponseType(typeof(SmokingStatisticsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetSmokingStatistics(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate,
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
            var statistics = await smokingStatisticsService.GetStatisticsAsync(
                userId,
                startDate,
                endDate,
                cancellationToken);

            var response = new SmokingStatisticsResponse(
                statistics.StartDate,
                statistics.EndDate,
                statistics.TotalDays,
                statistics.TotalCigarettes,
                statistics.TotalEvents,
                statistics.AverageCigarettesPerDay,
                statistics.AverageEventsPerDay,
                statistics.PeakTimeWindows.Select(w => new PeakTimeWindowResponse(
                    w.HourStart,
                    w.HourEnd,
                    w.EventCount,
                    w.CigaretteCount)).ToList());

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(ex.Message));
        }
    }
}
