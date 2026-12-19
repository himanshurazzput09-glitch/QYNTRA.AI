namespace Qyntra.Application.DTOs;

public record StudentDashboardDto(
    string FullName,
    string? TargetRole,
    int TotalAssessments,
    double AverageScore,
    int SkillsCompleted,
    double LearningHours,
    int LearningStreak,
    double OverallProgress,
    List<SkillProgressPointDto> SkillProgress,
    List<WeeklyActivityPointDto> WeeklyActivity,
    List<RecentActivityDto> RecentActivities,
    List<AssessmentSummaryDto> RecommendedAssessments,
    List<CourseDto> RecommendedCourses,
    List<string> AIRecommendations
);

public record SkillProgressPointDto(string Skill, double Score, int Attempts);
public record WeeklyActivityPointDto(string Day, int Minutes, int Assessments);
public record RecentActivityDto(string Type, string Title, string Subtitle, DateTime Timestamp);

public record AnalyticsOverviewDto(
    double OverallSkillScore,
    int LearningStreak,
    double TotalHoursSpent,
    int AssessmentsCompleted,
    int CodingProblemsSolved,
    int InterviewsCompleted,
    List<WeeklyActivityPointDto> WeeklyActivity,
    List<SkillProgressPointDto> SkillComparison,
    List<TopicPerformanceDto> TopicPerformance,
    AIReportDto? LatestAIReport
);

public record AIReportDto(
    Guid Id,
    string CurrentLevel,
    double OverallScore,
    List<string> Strengths,
    List<string> Weaknesses,
    List<string> ImprovementAreas,
    string ProgressSummary,
    List<string> Recommendations,
    string NextRecommendedAction,
    DateTime CreatedAt
);

public record CertificateDto(
    Guid Id,
    string CertificateNumber,
    string StudentName,
    string Title,
    DateTime IssuedAt,
    double Score,
    string VerificationCode,
    bool IsValid
);

public record NotificationDto(
    Guid Id,
    string Type,
    string Title,
    string Message,
    string? ActionUrl,
    bool IsRead,
    DateTime CreatedAt
);

public record AdminDashboardDto(
    int TotalUsers,
    int ActiveUsers,
    int TotalAssessments,
    int TotalAttempts,
    int TotalCourses,
    int TotalQuestions,
    int TotalCodingProblems,
    int TotalCertificates,
    List<RecentActivityDto> RecentAuditLogs
);

public record AdminUserDto(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    bool EmailConfirmed,
    DateTime CreatedAt
);

public record CreateQuestionRequest(
    Guid AssessmentId,
    string QuestionText,
    Domain.Enums.QuestionType QuestionType,
    Domain.Enums.DifficultyLevel Difficulty,
    string Topic,
    string Explanation,
    string? CorrectShortAnswer,
    List<CreateOptionRequest> Options
);

public record CreateOptionRequest(string OptionText, bool IsCorrect);
