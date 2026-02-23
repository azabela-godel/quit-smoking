using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuitSmoking.Application.Relapses;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Contracts.Relapses;

namespace QuitSmoking.Api.Controllers;

[ApiController]
[Route("api/v1/relapses")]
[Authorize]
public sealed class RelapsesController : ControllerBase
{
    private readonly LogRelapseService logRelapseService;

    public RelapsesController(LogRelapseService logRelapseService)
    {
        this.logRelapseService = logRelapseService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(LogRelapseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> LogRelapse(
        [FromBody] LogRelapseRequest request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        
        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var result = await logRelapseService.LogAsync(
            new LogRelapseCommand(userId, request.RelapseTimeUtc, request.Note),
            cancellationToken);

        if (!result.Succeeded)
        {
            return BadRequest(new ErrorResponse(result.ErrorMessage ?? "Failed to log relapse."));
        }

        var guidanceMessage = GenerateGuidanceMessage();

        var response = new LogRelapseResponse(
            result.RelapseId!.Value,
            result.RelapseTimeUtc!.Value,
            result.Note,
            guidanceMessage);

        return Created($"/api/v1/relapses/{response.Id}", response);
    }

    private static string GenerateGuidanceMessage()
    {
        return "Remember: a relapse is not a failure. It's a learning opportunity. " +
               "What you've learned so far still matters. Review your quit plan, " +
               "identify what triggered this relapse, and adjust your strategies. " +
               "You can start fresh right now.";
    }
}
