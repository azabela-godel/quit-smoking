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
    private readonly StatisticsComparisonService statisticsComparisonService;

    public StatisticsController(
        SmokingStatisticsService smokingStatisticsService,
        StatisticsComparisonService statisticsComparisonService)
    {
        this.smokingStatisticsService = smokingStatisticsService;
        this.statisticsComparisonService = statisticsComparisonService;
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

    [HttpGet("smoking/compare")]
    [ProducesResponseType(typeof(StatisticsComparisonResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompareSmokingStatistics(
        [FromQuery] DateOnly baselineStartDate,
        [FromQuery] DateOnly baselineEndDate,
        [FromQuery] DateOnly currentStartDate,
        [FromQuery] DateOnly currentEndDate,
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
            var comparison = await statisticsComparisonService.CompareStatisticsAsync(
                userId,
                baselineStartDate,
                baselineEndDate,
                currentStartDate,
                currentEndDate,
                cancellationToken);

            var response = new StatisticsComparisonResponse(
                MapToResponse(comparison.Baseline),
                MapToResponse(comparison.Current),
                new Contracts.Statistics.ComparisonMetrics(
                    comparison.Metrics.CigarettesPerDayReductionPercent,
                    comparison.Metrics.EventsPerDayReductionPercent,
                    comparison.Metrics.TotalCigarettesReductionPercent,
                    (int)comparison.Metrics.CigarettesPerDayDifference,
                    comparison.Metrics.EventsPerDayDifference));

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(ex.Message));
        }
    }

    private static SmokingStatisticsResponse MapToResponse(SmokingStatistics statistics)
    {
        return new SmokingStatisticsResponse(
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
    }
}
