using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Qyntra.Application.DTOs;
using Qyntra.Application.Interfaces;

namespace Qyntra.API.Controllers;

[ApiController]
[Route("api/tutor")]
[Authorize]
[EnableRateLimiting("tutor")]
public class TutorController : ControllerBase
{
    private readonly ITutorService _tutor;

    public TutorController(ITutorService tutor) => _tutor = tutor;

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("status")]
    public async Task<ActionResult<TutorStatusDto>> GetStatus()
        => Ok(await _tutor.GetStatusAsync(CurrentUserId));

    [HttpGet("conversations")]
    public async Task<ActionResult<List<TutorConversationDto>>> GetConversations()
        => Ok(await _tutor.GetConversationsAsync(CurrentUserId));

    [HttpPost("conversations")]
    public async Task<ActionResult<TutorConversationDto>> CreateConversation([FromBody] CreateTutorConversationRequest request)
        => Ok(await _tutor.CreateConversationAsync(CurrentUserId, request));

    [HttpGet("conversations/{id:guid}")]
    public async Task<ActionResult<TutorConversationDetailDto>> GetConversation(Guid id)
        => Ok(await _tutor.GetConversationAsync(CurrentUserId, id));

    [HttpPatch("conversations/{id:guid}")]
    public async Task<ActionResult<TutorConversationDto>> UpdateConversation(Guid id, [FromBody] UpdateTutorConversationRequest request)
        => Ok(await _tutor.UpdateConversationAsync(CurrentUserId, id, request));

    [HttpDelete("conversations/{id:guid}")]
    public async Task<IActionResult> DeleteConversation(Guid id)
    {
        await _tutor.DeleteConversationAsync(CurrentUserId, id);
        return Ok(new { message = "Conversation deleted." });
    }

    [HttpDelete("conversations/{id:guid}/messages")]
    public async Task<IActionResult> ClearMessages(Guid id)
    {
        await _tutor.ClearConversationMessagesAsync(CurrentUserId, id);
        return Ok(new { message = "Chat cleared." });
    }

    [HttpPost("conversations/{id:guid}/messages")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<SendTutorMessageResponse>> SendMessage(
        Guid id,
        [FromForm] string? content,
        [FromForm] string? mode,
        [FromForm] string? language,
        [FromForm] string? difficulty,
        [FromForm] string? subject,
        IFormFile? image,
        CancellationToken ct)
    {
        byte[]? bytes = null;
        if (image != null && image.Length > 0)
        {
            using var ms = new MemoryStream();
            await image.CopyToAsync(ms, ct);
            bytes = ms.ToArray();
        }

        var req = new SendTutorMessageRequest(content ?? string.Empty, mode, language, difficulty, subject);
        return Ok(await _tutor.SendMessageAsync(CurrentUserId, id, req, bytes, image?.ContentType, image?.FileName, ct));
    }

    [HttpPost("conversations/{id:guid}/messages/stream")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task StreamMessage(
        Guid id,
        [FromForm] string? content,
        [FromForm] string? mode,
        [FromForm] string? language,
        [FromForm] string? difficulty,
        [FromForm] string? subject,
        IFormFile? image,
        CancellationToken ct)
    {
        byte[]? bytes = null;
        if (image != null && image.Length > 0)
        {
            using var ms = new MemoryStream();
            await image.CopyToAsync(ms, ct);
            bytes = ms.ToArray();
        }

        Response.Headers.ContentType = "text/event-stream; charset=utf-8";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";

        var req = new SendTutorMessageRequest(content ?? string.Empty, mode, language, difficulty, subject);
        await foreach (var evt in _tutor.StreamMessageAsync(CurrentUserId, id, req, bytes, image?.ContentType, image?.FileName, ct))
        {
            await Response.WriteAsync($"data: {evt}\n\n", ct);
            await Response.Body.FlushAsync(ct);
        }
    }

    [HttpPost("messages/{messageId:guid}/regenerate")]
    public async Task<ActionResult<TutorMessageDto>> Regenerate(Guid messageId, CancellationToken ct)
        => Ok(await _tutor.RegenerateMessageAsync(CurrentUserId, messageId, ct));

    [HttpGet("progress")]
    public async Task<ActionResult<TutorLearningDashboardDto>> GetProgress()
        => Ok(await _tutor.GetLearningDashboardAsync(CurrentUserId));

    [HttpPost("progress/practice-result")]
    public async Task<ActionResult<TutorTopicProgressDto>> RecordPractice([FromBody] RecordTutorPracticeRequest request)
        => Ok(await _tutor.RecordPracticeResultAsync(CurrentUserId, request));
}
