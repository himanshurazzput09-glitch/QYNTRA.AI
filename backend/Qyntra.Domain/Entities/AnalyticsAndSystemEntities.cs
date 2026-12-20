using Qyntra.Domain.Common;
using Qyntra.Domain.Enums;

namespace Qyntra.Domain.Entities;

public class AIReport : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public string ReportType { get; set; } = "PerformanceAnalysis";
    public string CurrentLevel { get; set; } = "Intermediate";
    public double OverallScore { get; set; }
    public string StrengthsJson { get; set; } = "[]";
    public string WeaknessesJson { get; set; } = "[]";
    public string ImprovementAreasJson { get; set; } = "[]";
    public string ProgressSummary { get; set; } = string.Empty;
    public string RecommendationsJson { get; set; } = "[]";
    public string NextRecommendedAction { get; set; } = string.Empty;
}

public class Certificate : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid? CourseId { get; set; }
    public Course? Course { get; set; }

    public Guid? AssessmentAttemptId { get; set; }
    public AssessmentAttempt? AssessmentAttempt { get; set; }

    public string CertificateNumber { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public double Score { get; set; }
    public string VerificationCode { get; set; } = string.Empty;
    public bool IsValid { get; set; } = true;
}

public class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ActionUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
}

public class AuditLog : BaseEntity
{
    public Guid? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
}

public class InternshipEnrollment : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public string Track { get; set; } = string.Empty;
    public int DurationMonths { get; set; } = 6;
    public int DurationDays { get; set; } = 180;
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime TargetEndDate { get; set; } = DateTime.UtcNow.AddDays(180);
    public string Status { get; set; } = "InProgress";
    public string? ProjectTitle { get; set; }
    public string? ProjectUrl { get; set; }
    public string? ProjectSummary { get; set; }
    public Guid? CertificateId { get; set; }
    public DateTime? CompletedAt { get; set; }
}
