using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Qyntra.Application.DTOs;
using Qyntra.Application.Interfaces;

namespace Qyntra.API.Controllers;

[ApiController]
[Route("api/coach")]
[Authorize]
[EnableRateLimiting("tutor")]
public class CommunicationCoachController : ControllerBase
{
    private readonly ICommunicationCoachService _coach;

    public CommunicationCoachController(ICommunicationCoachService coach) => _coach = coach;

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("status")]
    public async Task<ActionResult<CoachStatusDto>> GetStatus()
        => Ok(await _coach.GetStatusAsync(CurrentUserId));

    [HttpGet("sessions")]
    public async Task<ActionResult<List<CoachSessionDto>>> GetSessions()
        => Ok(await _coach.GetSessionsAsync(CurrentUserId));

    [HttpGet("sessions/{id:guid}")]
    public async Task<ActionResult<CoachSessionDetailDto>> GetSession(Guid id)
        => Ok(await _coach.GetSessionAsync(CurrentUserId, id));

    [HttpPost("sessions")]
    public async Task<ActionResult<CoachSessionDetailDto>> StartSession([FromBody] StartCoachSessionRequest request, CancellationToken ct)
        => Ok(await _coach.StartSessionAsync(CurrentUserId, request, ct));

    [HttpPost("sessions/{id:guid}/turns")]
    public async Task<ActionResult<SendCoachTurnResponse>> SendTurn(Guid id, [FromBody] SendCoachTurnRequest request, CancellationToken ct)
        => Ok(await _coach.SendTurnAsync(CurrentUserId, id, request, ct));

    [HttpPost("sessions/{id:guid}/complete")]
    public async Task<ActionResult<CoachSessionDto>> CompleteSession(Guid id, [FromBody] CompleteCoachSessionRequest request, CancellationToken ct)
        => Ok(await _coach.CompleteSessionAsync(CurrentUserId, id, request, ct));

    [HttpDelete("sessions/{id:guid}")]
    public async Task<IActionResult> DeleteSession(Guid id)
    {
        await _coach.DeleteSessionAsync(CurrentUserId, id);
        return Ok(new { message = "Practice session deleted." });
    }

    [HttpGet("progress")]
    public async Task<ActionResult<CoachProgressDashboardDto>> GetProgress()
        => Ok(await _coach.GetProgressAsync(CurrentUserId));
}
