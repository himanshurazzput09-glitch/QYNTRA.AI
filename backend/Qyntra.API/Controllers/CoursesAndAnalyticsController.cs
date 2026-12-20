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
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly QyntraDbContext _db;
    public DashboardController(QyntraDbContext db) => _db = db;

    [HttpGet("student")]
    public async Task<ActionResult<StudentDashboardDto>> GetStudentDashboard()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users.Include(u => u.Profile).AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException("User not found.");

        var attempts = await _db.AssessmentAttempts
            .Include(a => a.Assessment).ThenInclude(asmt => asmt.Skill)
            .Where(a => a.UserId == userId && a.Status == AttemptStatus.Completed)
            .OrderByDescending(a => a.CompletedAt)
            .AsNoTracking()
            .ToListAsync();

        var enrollments = await _db.CourseEnrollments
            .Include(e => e.Course).ThenInclude(c => c.SkillCategory)
            .Where(e => e.UserId == userId)
            .AsNoTracking()
            .ToListAsync();

        var avgScore = attempts.Count == 0 ? 0 : Math.Round(attempts.Average(a => a.PercentageScore), 1);
        var skillsCompleted = attempts.Where(a => a.PercentageScore >= a.Assessment.PassingPercentage)
            .Select(a => a.Assessment.SkillId).Distinct().Count();
        var learningHours = Math.Round((user.Profile?.TotalLearningMinutes ?? 0) / 60.0, 1);

        var skillProgress = attempts
            .GroupBy(a => a.Assessment.Skill.Name)
            .Select(g => new SkillProgressPointDto(g.Key, Math.Round(g.Average(x => x.PercentageScore), 1), g.Count()))
            .ToList();

        var days = Enumerable.Range(0, 7).Select(i => DateTime.UtcNow.Date.AddDays(-6 + i)).ToList();
        var weeklyActivity = days.Select(d =>
        {
            var dayAttempts = attempts.Count(a => a.CompletedAt?.Date == d);
            var mins = dayAttempts * 20;
            return new WeeklyActivityPointDto(d.ToString("ddd"), mins, dayAttempts);
        }).ToList();

        var recentActivities = attempts.Take(5).Select(a => new RecentActivityDto(
            "Assessment", a.Assessment.Title, $"Scored {a.PercentageScore:F1}%", a.CompletedAt ?? a.StartedAt
        )).ToList();

        var recAssessments = await _db.Assessments
            .Include(a => a.Skill).Include(a => a.Questions)
            .Where(a => a.IsPublished)
            .OrderByDescending(a => a.CreatedAt)
            .Take(4)
            .AsNoTracking()
            .ToListAsync();

        var allPublishedCourses = await _db.Courses
            .Include(c => c.SkillCategory).Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .Where(c => c.IsPublished)
            .AsNoTracking()
            .ToListAsync();

        var targetKeywords = (user.Profile?.TargetRole ?? string.Empty)
            .Split(new[] { ' ', '/', '-', ',', '&' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(k => k.Length >= 3)
            .ToList();

        var recCourses = allPublishedCourses
            .OrderByDescending(c => targetKeywords.Count(k =>
                c.Title.Contains(k, StringComparison.OrdinalIgnoreCase) ||
                c.SkillCategory.Name.Contains(k, StringComparison.OrdinalIgnoreCase) ||
                c.Summary.Contains(k, StringComparison.OrdinalIgnoreCase)))
            .ThenByDescending(c => c.CreatedAt)
            .Take(3)
            .ToList();

        var overallProgress = enrollments.Count == 0 && attempts.Count == 0
            ? 0
            : Math.Round((avgScore * 0.6) + ((enrollments.Count == 0 ? 0 : enrollments.Average(e => e.ProgressPercentage)) * 0.4), 1);

        var aiRecs = new List<string>
        {
            attempts.Count == 0
                ? "Start your first AI Skill Assessment to establish a baseline."
                : $"Focus next on improving skills below 75% (current average: {avgScore:F1}%).",
            "Solve 2 coding challenges in the Coding Arena to sharpen algorithmic speed.",
            "Complete an AI Mock Interview to practice explaining architecture trade-offs."
        };

        return Ok(new StudentDashboardDto(
            user.FullName,
            user.Profile?.TargetRole,
            attempts.Count,
            avgScore,
            skillsCompleted,
            learningHours,
            user.Profile?.LearningStreak ?? 1,
            overallProgress,
            skillProgress,
            weeklyActivity,
            recentActivities,
            recAssessments.Select(a => new AssessmentSummaryDto(
                a.Id, a.SkillId, a.Skill.Name, a.Title, a.Description,
                a.Difficulty.ToString(), a.DurationMinutes, a.Questions.Count,
                a.PassingPercentage, a.IsAIGenerated)).ToList(),
            recCourses.Select(c =>
            {
                var enr = enrollments.FirstOrDefault(e => e.CourseId == c.Id);
                return new CourseDto(c.Id, c.SkillCategoryId, c.SkillCategory.Name, null, c.Title, c.Slug,
                    c.Summary, c.Description, c.ThumbnailUrl, c.Difficulty.ToString(), c.EstimatedHours,
                    c.Modules.Count, c.Modules.Sum(m => m.Lessons.Count), enr != null, enr?.IsBookmarked ?? false,
                    enr?.ProgressPercentage ?? 0, enr?.IsCompleted ?? false, c.IsPublished);
            }).ToList(),
            aiRecs
        ));
    }
}

[ApiController]
[Route("api/analytics")]
[Authorize]
public class AnalyticsController : ControllerBase
{
    private readonly QyntraDbContext _db;
    private readonly IGeminiAIService _ai;

    public AnalyticsController(QyntraDbContext db, IGeminiAIService ai)
    {
        _db = db;
        _ai = ai;
    }

    [HttpGet("overview")]
    public async Task<ActionResult<AnalyticsOverviewDto>> GetOverview()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var profile = await _db.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);

        var attempts = await _db.AssessmentAttempts
            .Include(a => a.Assessment).ThenInclude(asmt => asmt.Skill)
            .Where(a => a.UserId == userId && a.Status == AttemptStatus.Completed)
            .AsNoTracking()
            .ToListAsync();

        var codingSolved = await _db.CodingSubmissions
            .Where(s => s.UserId == userId && s.Status == SubmissionStatus.Accepted)
            .Select(s => s.ProblemId).Distinct().CountAsync();

        var interviewsCompleted = await _db.InterviewSessions
            .CountAsync(i => i.UserId == userId && i.Status == AttemptStatus.Completed);

        var avgScore = attempts.Count == 0 ? 0 : Math.Round(attempts.Average(a => a.PercentageScore), 1);

        var skillComparison = attempts
            .GroupBy(a => a.Assessment.Skill.Name)
            .Select(g => new SkillProgressPointDto(g.Key, Math.Round(g.Average(x => x.PercentageScore), 1), g.Count()))
            .ToList();

        var topicPerf = new List<TopicPerformanceDto>();
        foreach (var att in attempts.Where(a => !string.IsNullOrWhiteSpace(a.TopicBreakdownJson)))
        {
            var items = JsonSerializer.Deserialize<List<TopicPerformanceDto>>(att.TopicBreakdownJson!);
            if (items != null) topicPerf.AddRange(items);
        }

        var groupedTopics = topicPerf
            .GroupBy(t => t.Topic)
            .Select(g => new TopicPerformanceDto(g.Key, g.Sum(x => x.Correct), g.Sum(x => x.Total),
                g.Sum(x => x.Total) == 0 ? 0 : Math.Round((double)g.Sum(x => x.Correct) / g.Sum(x => x.Total) * 100, 1)))
            .ToList();

        var days = Enumerable.Range(0, 7).Select(i => DateTime.UtcNow.Date.AddDays(-6 + i)).ToList();
        var weekly = days.Select(d =>
        {
            var count = attempts.Count(a => a.CompletedAt?.Date == d);
            return new WeeklyActivityPointDto(d.ToString("ddd"), count * 25, count);
        }).ToList();

        var latestReport = await _db.AIReports
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .AsNoTracking()
            .FirstOrDefaultAsync();

        AIReportDto? reportDto = latestReport == null ? null : new AIReportDto(
            latestReport.Id, latestReport.CurrentLevel, latestReport.OverallScore,
            JsonSerializer.Deserialize<List<string>>(latestReport.StrengthsJson) ?? new(),
            JsonSerializer.Deserialize<List<string>>(latestReport.WeaknessesJson) ?? new(),
            JsonSerializer.Deserialize<List<string>>(latestReport.ImprovementAreasJson) ?? new(),
            latestReport.ProgressSummary,
            JsonSerializer.Deserialize<List<string>>(latestReport.RecommendationsJson) ?? new(),
            latestReport.NextRecommendedAction,
            latestReport.CreatedAt
        );

        return Ok(new AnalyticsOverviewDto(
            avgScore,
            profile?.LearningStreak ?? 1,
            Math.Round((profile?.TotalLearningMinutes ?? 0) / 60.0, 1),
            attempts.Count,
            codingSolved,
            interviewsCompleted,
            weekly,
            skillComparison,
            groupedTopics,
            reportDto
        ));
    }

    [HttpPost("ai-report")]
    public async Task<ActionResult<AIReportDto>> GenerateReport()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users.FindAsync(userId) ?? throw new KeyNotFoundException("User not found.");
        var overview = (await GetOverview()).Value!;

        var report = await _ai.GeneratePerformanceReportAsync(
            userId, user.FullName, overview.OverallSkillScore, overview.SkillComparison, overview.TopicPerformance);

        var entity = new AIReport
        {
            UserId = userId,
            ReportType = "PerformanceAnalysis",
            CurrentLevel = report.CurrentLevel,
            OverallScore = report.OverallScore,
            StrengthsJson = JsonSerializer.Serialize(report.Strengths),
            WeaknessesJson = JsonSerializer.Serialize(report.Weaknesses),
            ImprovementAreasJson = JsonSerializer.Serialize(report.ImprovementAreas),
            ProgressSummary = report.ProgressSummary,
            RecommendationsJson = JsonSerializer.Serialize(report.Recommendations),
            NextRecommendedAction = report.NextRecommendedAction
        };
        _db.AIReports.Add(entity);
        await _db.SaveChangesAsync();

        return Ok(report with { Id = entity.Id, CreatedAt = entity.CreatedAt });
    }
}

[ApiController]
[Route("api/certificates")]
public class CertificatesController : ControllerBase
{
    private readonly QyntraDbContext _db;
    private readonly ICertificatePdfService _pdf;

    public CertificatesController(QyntraDbContext db, ICertificatePdfService pdf)
    {
        _db = db;
        _pdf = pdf;
    }

    [Authorize]
    [HttpGet]
    public async Task<ActionResult<List<CertificateDto>>> GetMyCertificates()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var certs = await _db.Certificates
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.IssuedAt)
            .AsNoTracking()
            .ToListAsync();

        return Ok(certs.Select(c => new CertificateDto(
            c.Id, c.CertificateNumber, c.StudentName, c.Title, c.IssuedAt, c.Score, c.VerificationCode, c.IsValid
        )).ToList());
    }

    [Authorize]
    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> DownloadPdf(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var c = await _db.Certificates.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && (x.UserId == userId || User.IsInRole("Admin")))
            ?? throw new KeyNotFoundException("Certificate not found.");

        var dto = new CertificateDto(c.Id, c.CertificateNumber, c.StudentName, c.Title, c.IssuedAt, c.Score, c.VerificationCode, c.IsValid);
        var bytes = _pdf.GenerateCertificatePdf(dto);
        return File(bytes, "application/pdf", $"{c.CertificateNumber}.pdf");
    }

    [HttpGet("verify/{code}")]
    public async Task<ActionResult<CertificateDto>> Verify(string code)
    {
        var c = await _db.Certificates.AsNoTracking()
            .FirstOrDefaultAsync(x => x.VerificationCode == code || x.CertificateNumber == code)
            ?? throw new KeyNotFoundException("Certificate not found or invalid verification code.");

        return Ok(new CertificateDto(c.Id, c.CertificateNumber, c.StudentName, c.Title, c.IssuedAt, c.Score, c.VerificationCode, c.IsValid));
    }

    [HttpGet("qr/{code}")]
    public IActionResult GetQrCode(string code)
    {
        var bytes = _pdf.GenerateVerificationQrPng(code);
        return File(bytes, "image/png");
    }
}

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly QyntraDbContext _db;
    public NotificationsController(QyntraDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<NotificationDto>>> GetAll()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var list = await _db.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .AsNoTracking()
            .ToListAsync();

        return Ok(list.Select(n => new NotificationDto(n.Id, n.Type.ToString(), n.Title, n.Message, n.ActionUrl, n.IsRead, n.CreatedAt)).ToList());
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId)
            ?? throw new KeyNotFoundException("Notification not found.");
        n.IsRead = true;
        n.ReadAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { updated = true });
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var unread = await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
        foreach (var n in unread) { n.IsRead = true; n.ReadAt = DateTime.UtcNow; }
        await _db.SaveChangesAsync();
        return Ok(new { updated = unread.Count });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId)
            ?? throw new KeyNotFoundException("Notification not found.");
        _db.Notifications.Remove(n);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
