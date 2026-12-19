using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Qyntra.Application.DTOs;
using Qyntra.Application.Interfaces;
using Qyntra.Domain.Entities;
using Qyntra.Domain.Enums;
using Qyntra.Infrastructure.Data;

namespace Qyntra.API.Controllers;

[ApiController]
[Route("api/interviews")]
[Authorize]
public class InterviewController : ControllerBase
{
    private readonly QyntraDbContext _db;
    private readonly IGeminiAIService _ai;
    private readonly ICertificatePdfService _pdf;

    public InterviewController(QyntraDbContext db, IGeminiAIService ai, ICertificatePdfService pdf)
    {
        _db = db;
        _ai = ai;
        _pdf = pdf;
    }

    [AllowAnonymous]
    [HttpGet("categories")]
    public async Task<ActionResult<List<InterviewCategoryDto>>> GetCategories()
    {
        var cats = await _db.InterviewCategories
            .Include(c => c.Roles)
            .OrderBy(c => c.DisplayOrder)
            .AsNoTracking()
            .ToListAsync();

        return Ok(cats.Select(c => new InterviewCategoryDto(
            c.Id, c.Name, c.Slug, c.Description,
            c.Roles.OrderByDescending(r => r.IsPopular).ThenBy(r => r.Name)
                .Select(r => new InterviewRoleDto(r.Id, c.Id, c.Name, r.Name, r.Slug, r.DefaultSkillsCsv, r.IsPopular))
                .ToList()
        )).ToList());
    }

    [HttpGet]
    public async Task<ActionResult<List<InterviewSessionDto>>> GetSessions()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var sessions = await _db.InterviewSessions
            .Include(s => s.Questions).ThenInclude(q => q.Answer)
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return Ok(sessions.Select(MapSession).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InterviewSessionDto>> GetSession(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var session = await _db.InterviewSessions
            .Include(s => s.Questions).ThenInclude(q => q.Answer)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId)
            ?? throw new KeyNotFoundException("Interview session not found.");

        return Ok(MapSession(session));
    }

    [HttpGet("{id:guid}/report-pdf")]
    public async Task<IActionResult> DownloadReportPdf(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        var session = await _db.InterviewSessions
            .Include(s => s.Questions).ThenInclude(q => q.Answer)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId)
            ?? throw new KeyNotFoundException("Interview session not found.");

        var dto = MapSession(session);
        var bytes = _pdf.GenerateInterviewReportPdf(dto, user?.FullName ?? "Candidate");
        return File(bytes, "application/pdf", $"QYNTRA-Interview-Report-{id.ToString("N")[..6]}.pdf");
    }

    [HttpPost("start")]
    public async Task<ActionResult<InterviewSessionDto>> StartSession([FromBody] StartInterviewRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var jobRole = string.IsNullOrWhiteSpace(request.JobRole) ? request.Category : request.JobRole;
        var count = Math.Clamp(request.QuestionCount, 3, 30);

        var diffEnum = Enum.TryParse<DifficultyLevel>(request.Difficulty, true, out var parsedDiff)
            ? parsedDiff
            : DifficultyLevel.Intermediate;

        var generated = await _ai.GenerateInterviewQuestionsAsync(
            request.Category,
            jobRole,
            request.Difficulty,
            request.InterviewType,
            request.ExperienceLevel,
            count,
            request.SpecificSkills,
            request.JobDescription,
            request.CompanyType,
            request.ResumeText);

        var session = new InterviewSession
        {
            UserId = userId,
            Category = request.Category,
            JobRole = jobRole,
            InterviewType = request.InterviewType,
            ExperienceLevel = request.ExperienceLevel,
            SpecificSkills = request.SpecificSkills,
            JobDescription = request.JobDescription,
            CompanyType = request.CompanyType,
            Difficulty = diffEnum,
            Status = AttemptStatus.InProgress
        };

        int idx = 1;
        foreach (var q in generated)
        {
            session.Questions.Add(new InterviewQuestion
            {
                QuestionText = q.QuestionText,
                ExpectedKeyPoints = q.ExpectedKeyPoints,
                TopicTag = q.TopicTag,
                OrderIndex = idx++
            });
        }

        _db.InterviewSessions.Add(session);
        await _db.SaveChangesAsync();

        return Ok(MapSession(session));
    }

    [HttpPost("answer")]
    public async Task<ActionResult<InterviewSessionDto>> SubmitAnswer([FromBody] SubmitInterviewAnswerRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var session = await _db.InterviewSessions
            .Include(s => s.Questions).ThenInclude(q => q.Answer)
            .FirstOrDefaultAsync(s => s.Id == request.SessionId && s.UserId == userId)
            ?? throw new KeyNotFoundException("Interview session not found.");

        var question = session.Questions.FirstOrDefault(q => q.Id == request.QuestionId)
            ?? throw new KeyNotFoundException("Interview question not found.");

        var eval = await _ai.EvaluateInterviewAnswerAsync(
            session.Category, session.JobRole, session.Difficulty.ToString(), question.QuestionText, question.ExpectedKeyPoints, request.AnswerText);

        if (question.Answer == null)
        {
            question.Answer = new InterviewAnswer { QuestionId = question.Id };
            _db.InterviewAnswers.Add(question.Answer);
        }

        question.Answer.UserAnswerText = request.AnswerText;
        question.Answer.ScoreOutOf10 = eval.ScoreOutOf10;
        question.Answer.TechnicalScore = eval.TechnicalScore;
        question.Answer.CommunicationScore = eval.CommunicationScore;
        question.Answer.OverallScore = eval.OverallScore;
        question.Answer.TechnicalFeedback = eval.TechnicalFeedback;
        question.Answer.CommunicationFeedback = eval.CommunicationFeedback;
        question.Answer.MissingPointsJson = JsonSerializer.Serialize(eval.MissingPoints);
        question.Answer.MistakesJson = JsonSerializer.Serialize(eval.Mistakes);
        question.Answer.SuggestionsJson = JsonSerializer.Serialize(eval.Suggestions);
        question.Answer.SuggestedImprovedAnswer = eval.SuggestedImprovedAnswer;

        var answered = session.Questions.Where(q => q.Answer != null).ToList();
        session.OverallScore = answered.Count == 0 ? 0 : Math.Round(answered.Average(q => q.Answer!.OverallScore), 1);

        if (answered.Count == session.Questions.Count)
        {
            session.Status = AttemptStatus.Completed;
            session.CompletedAt = DateTime.UtcNow;
            var perfLevel = session.OverallScore >= 85 ? "Strong / Job-Ready" : session.OverallScore >= 70 ? "Competent" : "Needs Targeted Practice";
            session.FeedbackSummary = $"Completed {session.JobRole} ({session.InterviewType}) interview with {session.OverallScore:F1}% ({perfLevel}).";
            session.StrengthsJson = JsonSerializer.Serialize(answered.Where(a => a.Answer!.OverallScore >= 75).Select(a => a.TopicTag).Distinct().Take(4).ToList());
            session.WeaknessesJson = JsonSerializer.Serialize(answered.Where(a => a.Answer!.OverallScore < 75).Select(a => a.TopicTag).Distinct().Take(4).ToList());
            session.RecommendationsJson = JsonSerializer.Serialize(new List<string>
            {
                $"Review improved sample answers for {session.JobRole}",
                "Practice weak topics using STAR method with measurable metrics"
            });
        }

        await _db.SaveChangesAsync();
        return Ok(MapSession(session));
    }

    private static InterviewSessionDto MapSession(InterviewSession s)
    {
        var strengths = string.IsNullOrWhiteSpace(s.StrengthsJson) ? new List<string>() : JsonSerializer.Deserialize<List<string>>(s.StrengthsJson) ?? new();
        var weaknesses = string.IsNullOrWhiteSpace(s.WeaknessesJson) ? new List<string>() : JsonSerializer.Deserialize<List<string>>(s.WeaknessesJson) ?? new();
        var recs = string.IsNullOrWhiteSpace(s.RecommendationsJson) ? new List<string>() : JsonSerializer.Deserialize<List<string>>(s.RecommendationsJson) ?? new();

        return new InterviewSessionDto(
            s.Id, s.Category, string.IsNullOrWhiteSpace(s.JobRole) ? s.Category : s.JobRole,
            s.InterviewType, s.ExperienceLevel, s.Difficulty.ToString(), s.Status.ToString(),
            s.OverallScore, s.FeedbackSummary, strengths, weaknesses, recs, s.CreatedAt, s.CompletedAt,
            s.Questions.OrderBy(q => q.OrderIndex).Select(q => new InterviewQuestionDto(
                q.Id, q.QuestionText, q.TopicTag, q.OrderIndex,
                q.Answer == null ? null : new InterviewAnswerDto(
                    q.Answer.UserAnswerText, q.Answer.ScoreOutOf10, q.Answer.TechnicalScore, q.Answer.CommunicationScore,
                    q.Answer.OverallScore, q.Answer.TechnicalFeedback, q.Answer.CommunicationFeedback,
                    JsonSerializer.Deserialize<List<string>>(q.Answer.MissingPointsJson) ?? new(),
                    JsonSerializer.Deserialize<List<string>>(q.Answer.MistakesJson) ?? new(),
                    JsonSerializer.Deserialize<List<string>>(q.Answer.SuggestionsJson) ?? new(),
                    q.Answer.SuggestedImprovedAnswer
                )
            )).ToList()
        );
    }
}

[ApiController]
[Route("api/roadmaps")]
[Authorize]
public class RoadmapsController : ControllerBase
{
    private readonly QyntraDbContext _db;
    private readonly IGeminiAIService _ai;

    public RoadmapsController(QyntraDbContext db, IGeminiAIService ai)
    {
        _db = db;
        _ai = ai;
    }

    [HttpGet]
    public async Task<ActionResult<List<RoadmapDto>>> GetRoadmaps()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var roadmaps = await _db.LearningRoadmaps
            .Include(r => r.Items)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return Ok(roadmaps.Select(MapRoadmap).ToList());
    }

    [HttpPost("generate")]
    public async Task<ActionResult<RoadmapDto>> Generate([FromBody] GenerateRoadmapRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var recentAttempts = await _db.AssessmentAttempts
            .Where(a => a.UserId == userId && a.AIAnalysisJson != null)
            .OrderByDescending(a => a.CompletedAt)
            .Take(3)
            .ToListAsync();

        var weakTopics = new List<string>();
        foreach (var att in recentAttempts)
        {
            var analysis = JsonSerializer.Deserialize<AIWeaknessAnalysisDto>(att.AIAnalysisJson!);
            if (analysis?.WeakTopics != null) weakTopics.AddRange(analysis.WeakTopics);
        }

        var (summary, weeks, items) = await _ai.GenerateRoadmapAsync(
            request.CareerGoal, request.CurrentLevel, request.DailyMinutes, request.LearningPreference, weakTopics.Distinct().ToList());

        var roadmap = new LearningRoadmap
        {
            UserId = userId,
            CareerGoal = request.CareerGoal,
            CurrentLevel = request.CurrentLevel,
            DailyMinutes = request.DailyMinutes,
            LearningPreference = request.LearningPreference,
            Summary = summary,
            EstimatedWeeks = weeks,
            IsActive = true
        };

        int idx = 1;
        foreach (var item in items)
        {
            roadmap.Items.Add(new RoadmapItem
            {
                Title = item.Title,
                TopicsJson = JsonSerializer.Serialize(item.Topics),
                SubtopicsJson = JsonSerializer.Serialize(item.Subtopics),
                EstimatedDurationHours = item.Hours,
                Difficulty = item.Difficulty,
                Status = RoadmapItemStatus.NotStarted,
                OrderIndex = idx++,
                PracticeQuestionsJson = JsonSerializer.Serialize(item.PracticeQuestions),
                ResourcesJson = JsonSerializer.Serialize(item.Resources)
            });
        }

        _db.LearningRoadmaps.Add(roadmap);
        await _db.SaveChangesAsync();

        return Ok(MapRoadmap(roadmap));
    }

    [HttpPatch("items/{itemId:guid}/status")]
    public async Task<ActionResult<RoadmapItemDto>> UpdateItemStatus(Guid itemId, [FromBody] UpdateRoadmapItemStatusRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var item = await _db.RoadmapItems
            .Include(i => i.Roadmap)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Roadmap.UserId == userId)
            ?? throw new KeyNotFoundException("Roadmap item not found.");

        item.Status = request.Status;
        await _db.SaveChangesAsync();

        return Ok(MapItem(item));
    }

    private static RoadmapDto MapRoadmap(LearningRoadmap r)
    {
        var items = r.Items.OrderBy(i => i.OrderIndex).Select(MapItem).ToList();
        var completed = items.Count(i => i.Status == nameof(RoadmapItemStatus.Completed));
        var pct = items.Count == 0 ? 0 : Math.Round((double)completed / items.Count * 100, 1);

        return new RoadmapDto(
            r.Id, r.CareerGoal, r.CurrentLevel.ToString(), r.DailyMinutes,
            r.LearningPreference, r.Summary, r.EstimatedWeeks, pct, items
        );
    }

    private static RoadmapItemDto MapItem(RoadmapItem i) => new(
        i.Id,
        i.Title,
        JsonSerializer.Deserialize<List<string>>(i.TopicsJson) ?? new(),
        JsonSerializer.Deserialize<List<string>>(i.SubtopicsJson) ?? new(),
        i.EstimatedDurationHours,
        i.Difficulty.ToString(),
        i.Status.ToString(),
        i.OrderIndex,
        JsonSerializer.Deserialize<List<string>>(i.PracticeQuestionsJson) ?? new(),
        JsonSerializer.Deserialize<List<string>>(i.ResourcesJson) ?? new()
    );
}
