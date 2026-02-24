using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuitSmoking.Application.QuitPlans;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Contracts.QuitPlans;
using QuitSmoking.Domain.QuitPlans;

namespace QuitSmoking.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/quit-plans")]
public sealed class QuitPlansController : ControllerBase
{
    private readonly GenerateQuitPlanService generateQuitPlanService;
    private readonly GetCurrentQuitPlanService getCurrentQuitPlanService;
    private readonly AcceptQuitPlanService acceptQuitPlanService;
    private readonly CompleteQuitPlanTaskService completeTaskService;
    private readonly AdjustQuitPlanService adjustQuitPlanService;

    public QuitPlansController(
        GenerateQuitPlanService generateQuitPlanService,
        GetCurrentQuitPlanService getCurrentQuitPlanService,
        AcceptQuitPlanService acceptQuitPlanService,
        CompleteQuitPlanTaskService completeTaskService,
        AdjustQuitPlanService adjustQuitPlanService)
    {
        this.generateQuitPlanService = generateQuitPlanService;
        this.getCurrentQuitPlanService = getCurrentQuitPlanService;
        this.acceptQuitPlanService = acceptQuitPlanService;
        this.completeTaskService = completeTaskService;
        this.adjustQuitPlanService = adjustQuitPlanService;
    }

    [HttpPost("generate")]
    [ProducesResponseType(typeof(GenerateQuitPlanResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GeneratePlan(
        [FromBody] GenerateQuitPlanRequest request,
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
            var result = await generateQuitPlanService.GenerateAsync(
                userId,
                request.StartDate,
                request.EndDate,
                additionalConstraints: request.AdditionalConstraints,
                cancellationToken: cancellationToken);

            if (!result.Succeeded)
            {
                return BadRequest(new ErrorResponse(result.ErrorMessage!));
            }

            var response = MapToGenerateResponse(result.Plan!);
            return CreatedAtAction(nameof(GetCurrentPlan), new { }, response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse(ex.Message));
        }
    }

    [HttpGet("current")]
    [ProducesResponseType(typeof(QuitPlanResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrentPlan(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var plan = await getCurrentQuitPlanService.GetCurrentAsync(userId, cancellationToken);

        if (plan == null)
        {
            return NotFound();
        }

        var response = MapToResponse(plan);
        return Ok(response);
    }

    [HttpGet("latest")]
    [ProducesResponseType(typeof(QuitPlanResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLatestPlan(CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var plan = await getCurrentQuitPlanService.GetLatestAsync(userId, cancellationToken);

        if (plan == null)
        {
            return NotFound();
        }

        var response = MapToResponse(plan);
        return Ok(response);
    }

    [HttpPost("{id}/accept")]
    [ProducesResponseType(typeof(AcceptPlanResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AcceptPlan(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var result = await acceptQuitPlanService.AcceptAsync(id, userId, cancellationToken);

        if (!result.Succeeded)
        {
            if (result.ErrorMessage!.Contains("not found"))
            {
                return NotFound();
            }
            return BadRequest(new ErrorResponse(result.ErrorMessage));
        }

        var response = new AcceptPlanResponse(
            result.Plan!.Id,
            result.Plan.Status.ToString(),
            result.Plan.AcceptedAtUtc!.Value
        );

        return Ok(response);
    }

    [HttpPost("tasks/{taskId}/complete")]
    [ProducesResponseType(typeof(CompleteTaskResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CompleteTask(
        [FromRoute] Guid taskId,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var result = await completeTaskService.CompleteAsync(taskId, userId, cancellationToken);

        if (!result.Succeeded)
        {
            if (result.ErrorMessage!.Contains("not found") || result.ErrorMessage.Contains("permission"))
            {
                return NotFound();
            }
            return BadRequest(new ErrorResponse(result.ErrorMessage));
        }

        var response = new CompleteTaskResponse(
            result.Task!.Id,
            result.Task.Status.ToString(),
            result.Task.CompletedAtUtc!.Value
        );

        return Ok(response);
    }

    [HttpPost("tasks/{taskId}/uncomplete")]
    [ProducesResponseType(typeof(CompleteTaskResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UncompleteTask(
        [FromRoute] Guid taskId,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var result = await completeTaskService.UncompleteAsync(taskId, userId, cancellationToken);

        if (!result.Succeeded)
        {
            if (result.ErrorMessage!.Contains("not found") || result.ErrorMessage.Contains("permission"))
            {
                return NotFound();
            }
            return BadRequest(new ErrorResponse(result.ErrorMessage));
        }

        var response = new CompleteTaskResponse(
            result.Task!.Id,
            result.Task.Status.ToString(),
            result.Task.CompletedAtUtc
        );

        return Ok(response);
    }

    [HttpPost("{planId}/adjust")]
    [ProducesResponseType(typeof(AdjustQuitPlanResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AdjustPlan(
        [FromRoute] Guid planId,
        [FromBody] AdjustQuitPlanRequest request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ErrorResponse("Invalid or missing user ID."));
        }

        var result = await adjustQuitPlanService.AdjustAsync(
            planId,
            userId,
            request.Reason,
            cancellationToken);

        if (!result.Succeeded)
        {
            if (result.ErrorMessage!.Contains("not found"))
            {
                return NotFound(new ErrorResponse(result.ErrorMessage));
            }

            if (result.ErrorMessage.Contains("permission"))
            {
                return Unauthorized(new ErrorResponse(result.ErrorMessage));
            }

            return BadRequest(new ErrorResponse(result.ErrorMessage));
        }

        var response = new AdjustQuitPlanResponse(
            result.NewPlan!.Id,
            result.NewPlan.Version,
            result.PreviousVersion!.Value,
            result.Adjustment!.TriggerType,
            result.Adjustment.Reason,
            result.NewPlan.StartDate,
            result.NewPlan.EndDate,
            result.NewPlan.Title,
            result.NewPlan.Description,
            result.NewPlan.Tasks.Select(t => new QuitPlanTaskResponse(
                t.Id,
                t.Title,
                t.Description,
                t.ScheduledDate,
                t.DayNumber,
                t.Category,
                t.Status.ToString(),
                t.CompletedAtUtc
            )).ToList()
        );

        return CreatedAtAction(
            nameof(GetCurrentPlan),
            new { },
            response);
    }

    private GenerateQuitPlanResponse MapToGenerateResponse(QuitPlan plan)
    {
        return new GenerateQuitPlanResponse(
            plan.Id,
            plan.Version,
            plan.StartDate,
            plan.EndDate,
            plan.Title,
            plan.Description,
            plan.Status.ToString(),
            plan.CreatedAtUtc,
            plan.Tasks.Select(t => new QuitPlanTaskResponse(
                t.Id,
                t.Title,
                t.Description,
                t.ScheduledDate,
                t.DayNumber,
                t.Category,
                t.Status.ToString(),
                t.CompletedAtUtc
            )).ToList()
        );
    }

    private QuitPlanResponse MapToResponse(QuitPlan plan)
    {
        return new QuitPlanResponse(
            plan.Id,
            plan.Version,
            plan.StartDate,
            plan.EndDate,
            plan.Title,
            plan.Description,
            plan.Status.ToString(),
            plan.CreatedAtUtc,
            plan.AcceptedAtUtc,
            plan.Tasks.Select(t => new QuitPlanTaskResponse(
                t.Id,
                t.Title,
                t.Description,
                t.ScheduledDate,
                t.DayNumber,
                t.Category,
                t.Status.ToString(),
                t.CompletedAtUtc
            )).ToList()
        );
    }
}
