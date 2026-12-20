using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Qyntra.Application.DTOs;
using Qyntra.Domain.Entities;
using Qyntra.Domain.Enums;
using Qyntra.Infrastructure.Data;

namespace Qyntra.API.Controllers;

[ApiController]
[Route("api/internships")]
[Authorize]
public class InternshipsController : ControllerBase
{
    private readonly QyntraDbContext _db;

    public InternshipsController(QyntraDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<InternshipEnrollmentDto>>> GetMyInternships()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var list = await _db.InternshipEnrollments
            .Where(i => i.UserId == userId)
            .OrderByDescending(i => i.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        var milestones = await ComputeMilestonesAsync(userId);
        var certIds = list.Where(x => x.CertificateId.HasValue).Select(x => x.CertificateId!.Value).ToList();
        var certs = certIds.Count > 0
            ? await _db.Certificates.Where(c => certIds.Contains(c.Id)).AsNoTracking().ToDictionaryAsync(c => c.Id)
            : new Dictionary<Guid, Certificate>();

        return Ok(list.Select(e => ToDto(e, milestones, e.CertificateId.HasValue && certs.TryGetValue(e.CertificateId.Value, out var c) ? c : null)).ToList());
    }

    [HttpPost("enroll")]
    public async Task<ActionResult<InternshipEnrollmentDto>> Enroll([FromBody] EnrollInternshipRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var duration = Math.Clamp(request.DurationMonths, 3, 12);
        var days = duration == 12 ? 365 : duration * 30;
        var track = string.IsNullOrWhiteSpace(request.Track) ? "Full Stack Software Engineering" : request.Track.Trim();

        var enrollment = new InternshipEnrollment
        {
            UserId = userId,
            Track = track,
            DurationMonths = duration,
            DurationDays = days,
            StartDate = DateTime.UtcNow,
            TargetEndDate = DateTime.UtcNow.AddDays(days),
            Status = "InProgress"
        };

        _db.InternshipEnrollments.Add(enrollment);
        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            Type = NotificationType.NewCourseAvailable,
            Title = $"Enrolled in {duration}-Month Internship",
            Message = $"You enrolled in {track} ({days} Days). Complete all 4 milestones to unlock your certificate.",
            ActionUrl = "/dashboard/internships"
        });
        await _db.SaveChangesAsync();

        var milestones = await ComputeMilestonesAsync(userId);
        return Ok(ToDto(enrollment, milestones, null));
    }

    [HttpPost("{id:guid}/submit-project")]
    public async Task<ActionResult<InternshipEnrollmentDto>> SubmitProject(Guid id, [FromBody] SubmitInternshipProjectRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var enrollment = await _db.InternshipEnrollments.FirstOrDefaultAsync(i => i.Id == id && i.UserId == userId)
            ?? throw new KeyNotFoundException("Internship enrollment not found.");

        if (string.IsNullOrWhiteSpace(request.ProjectTitle) || request.ProjectTitle.Trim().Length < 3)
            return BadRequest(new { message = "Please enter a valid Capstone Project title (at least 3 characters)." });

        if (string.IsNullOrWhiteSpace(request.ProjectSummary) || request.ProjectSummary.Trim().Length < 20)
            return BadRequest(new { message = "Please write a brief summary of what you built (at least 20 characters)." });

        enrollment.ProjectTitle = request.ProjectTitle.Trim();
        enrollment.ProjectUrl = string.IsNullOrWhiteSpace(request.ProjectUrl) ? null : request.ProjectUrl.Trim();
        enrollment.ProjectSummary = request.ProjectSummary.Trim();
        enrollment.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        var milestones = await ComputeMilestonesAsync(userId);
        Certificate? cert = enrollment.CertificateId.HasValue
            ? await _db.Certificates.AsNoTracking().FirstOrDefaultAsync(c => c.Id == enrollment.CertificateId.Value)
            : null;
        return Ok(ToDto(enrollment, milestones, cert));
    }

    [HttpPost("{id:guid}/claim-certificate")]
    public async Task<ActionResult<InternshipEnrollmentDto>> ClaimCertificate(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var enrollment = await _db.InternshipEnrollments.FirstOrDefaultAsync(i => i.Id == id && i.UserId == userId)
            ?? throw new KeyNotFoundException("Internship enrollment not found.");

        if (enrollment.CertificateId.HasValue)
        {
            var existing = await _db.Certificates.AsNoTracking().FirstOrDefaultAsync(c => c.Id == enrollment.CertificateId.Value);
            var msExisting = await ComputeMilestonesAsync(userId);
            return Ok(ToDto(enrollment, msExisting, existing));
        }

        var milestones = await ComputeMilestonesAsync(userId);
        var projectDone = !string.IsNullOrWhiteSpace(enrollment.ProjectTitle) && !string.IsNullOrWhiteSpace(enrollment.ProjectSummary);

        var pending = new List<string>();
        if (!milestones.AssessmentPassed) pending.Add("Pass at least 1 Skill Assessment");
        if (!milestones.CodingSolved) pending.Add("Solve at least 1 Coding Challenge (Accepted)");
        if (!milestones.InterviewCompleted) pending.Add("Complete at least 1 AI Mock Interview");
        if (!projectDone) pending.Add("Submit your Capstone Project deliverable");

        if (pending.Count > 0)
        {
            return BadRequest(new
            {
                message = $"Internship not completed yet! Pending milestones: {string.Join(", ", pending)}."
            });
        }

        var user = await _db.Users.FindAsync(userId) ?? throw new KeyNotFoundException("User not found.");
        var scores = new List<double>();
        if (milestones.AvgAssessmentScore > 0) scores.Add(milestones.AvgAssessmentScore);
        if (milestones.AvgInterviewScore > 0) scores.Add(milestones.AvgInterviewScore);
        scores.Add(Math.Min(98, 80 + milestones.CodingAcceptedCount * 4));
        var finalScore = Math.Round(Math.Clamp(scores.Average(), 68, 99), 1);

        var title = $"{enrollment.DurationMonths}-Month ({enrollment.DurationDays} Days) Virtual Internship in {enrollment.Track}";
        var certNumber = $"QYN-INT-{enrollment.DurationMonths}M-{DateTime.UtcNow:yyyyMM}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
        var verCode = $"VER-INT-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";

        var cert = new Certificate
        {
            UserId = userId,
            CertificateNumber = certNumber,
            StudentName = user.FullName,
            Title = title,
            Score = finalScore,
            VerificationCode = verCode,
            IsValid = true
        };

        _db.Certificates.Add(cert);
        enrollment.Status = "Completed";
        enrollment.CertificateId = cert.Id;
        enrollment.CompletedAt = DateTime.UtcNow;
        enrollment.UpdatedAt = DateTime.UtcNow;

        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            Type = NotificationType.CertificateGenerated,
            Title = $"{enrollment.DurationMonths}-Month Internship Certificate Issued",
            Message = $"Congratulations! You completed {title} and earned certificate {certNumber}.",
            ActionUrl = "/dashboard/internships"
        });

        await _db.SaveChangesAsync();
        return Ok(ToDto(enrollment, milestones, cert));
    }

    private async Task<(bool AssessmentPassed, double AvgAssessmentScore, bool CodingSolved, int CodingAcceptedCount, bool InterviewCompleted, double AvgInterviewScore)> ComputeMilestonesAsync(Guid userId)
    {
        var attempts = await _db.AssessmentAttempts
            .Include(a => a.Assessment)
            .Where(a => a.UserId == userId && a.Status == AttemptStatus.Completed)
            .AsNoTracking()
            .ToListAsync();
        var passedAttempts = attempts.Where(a => a.PercentageScore >= a.Assessment.PassingPercentage).ToList();

        var codingAccepted = await _db.CodingSubmissions
            .CountAsync(s => s.UserId == userId && s.Status == SubmissionStatus.Accepted);

        var interviews = await _db.InterviewSessions
            .Where(i => i.UserId == userId && i.Status == AttemptStatus.Completed)
            .AsNoTracking()
            .ToListAsync();

        return (
            passedAttempts.Count > 0,
            passedAttempts.Count > 0 ? passedAttempts.Average(a => a.PercentageScore) : 0,
            codingAccepted > 0,
            codingAccepted,
            interviews.Count > 0,
            interviews.Count > 0 ? interviews.Average(i => i.OverallScore) : 0
        );
    }

    private static InternshipEnrollmentDto ToDto(
        InternshipEnrollment e,
        (bool AssessmentPassed, double AvgAssessmentScore, bool CodingSolved, int CodingAcceptedCount, bool InterviewCompleted, double AvgInterviewScore) m,
        Certificate? cert)
    {
        var projectDone = !string.IsNullOrWhiteSpace(e.ProjectTitle) && !string.IsNullOrWhiteSpace(e.ProjectSummary);
        var doneCount = (m.AssessmentPassed ? 1 : 0) + (m.CodingSolved ? 1 : 0) + (m.InterviewCompleted ? 1 : 0) + (projectDone ? 1 : 0);
        var progress = Math.Round(doneCount / 4.0 * 100, 0);

        return new InternshipEnrollmentDto(
            e.Id,
            e.Track,
            e.DurationMonths,
            e.DurationDays,
            e.StartDate,
            e.TargetEndDate,
            e.Status,
            progress,
            m.AssessmentPassed,
            m.CodingSolved,
            m.InterviewCompleted,
            projectDone,
            e.ProjectTitle,
            e.ProjectUrl,
            e.ProjectSummary,
            e.CompletedAt,
            cert == null ? null : new CertificateDto(cert.Id, cert.CertificateNumber, cert.StudentName, cert.Title, cert.IssuedAt, cert.Score, cert.VerificationCode, cert.IsValid)
        );
    }
}

public record EnrollInternshipRequest(string Track, int DurationMonths = 6);
public record SubmitInternshipProjectRequest(string ProjectTitle, string? ProjectUrl, string ProjectSummary);

public record InternshipEnrollmentDto(
    Guid Id,
    string Track,
    int DurationMonths,
    int DurationDays,
    DateTime StartDate,
    DateTime TargetEndDate,
    string Status,
    double ProgressPercentage,
    bool AssessmentPassed,
    bool CodingSolved,
    bool InterviewCompleted,
    bool ProjectSubmitted,
    string? ProjectTitle,
    string? ProjectUrl,
    string? ProjectSummary,
    DateTime? CompletedAt,
    CertificateDto? Certificate
);
