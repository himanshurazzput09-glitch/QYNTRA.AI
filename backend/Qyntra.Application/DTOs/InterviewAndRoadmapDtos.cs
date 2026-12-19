using System.ComponentModel.DataAnnotations;
using Qyntra.Domain.Enums;

namespace Qyntra.Application.DTOs;

public record GenerateRoadmapRequest(
    [Required] string CareerGoal,
    DifficultyLevel CurrentLevel = DifficultyLevel.Beginner,
    [Range(15, 480)] int DailyMinutes = 60,
    string LearningPreference = "Hands-on Projects & Practice"
);

public record RoadmapDto(
    Guid Id,
    string CareerGoal,
    string CurrentLevel,
    int DailyMinutes,
    string LearningPreference,
    string Summary,
    int EstimatedWeeks,
    double CompletionPercentage,
    List<RoadmapItemDto> Items
);

public record RoadmapItemDto(
    Guid Id,
    string Title,
    List<string> Topics,
    List<string> Subtopics,
    double EstimatedDurationHours,
    string Difficulty,
    string Status,
    int OrderIndex,
    List<string> PracticeQuestions,
    List<string> Resources
);

public record UpdateRoadmapItemStatusRequest([Required] RoadmapItemStatus Status);

public record InterviewCategoryDto(
    Guid Id,
    string Name,
    string Slug,
    string Description,
    List<InterviewRoleDto> Roles
);

public record InterviewRoleDto(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string Name,
    string Slug,
    string DefaultSkillsCsv,
    bool IsPopular
);

public record StartInterviewRequest(
    [Required] string Category,
    string? JobRole = null,
    string Difficulty = "Intermediate",
    string InterviewType = "Mixed",
    int QuestionCount = 5,
    string ExperienceLevel = "0-1 Years",
    string? SpecificSkills = null,
    string? JobDescription = null,
    string? CompanyType = null,
    string? ResumeText = null
);

public record InterviewSessionDto(
    Guid Id,
    string Category,
    string JobRole,
    string InterviewType,
    string ExperienceLevel,
    string Difficulty,
    string Status,
    double OverallScore,
    string? FeedbackSummary,
    List<string> Strengths,
    List<string> Weaknesses,
    List<string> Recommendations,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    List<InterviewQuestionDto> Questions
);

public record InterviewQuestionDto(
    Guid Id,
    string QuestionText,
    string TopicTag,
    int OrderIndex,
    InterviewAnswerDto? Answer
);

public record InterviewAnswerDto(
    string UserAnswerText,
    double ScoreOutOf10,
    double TechnicalScore,
    double CommunicationScore,
    double OverallScore,
    string TechnicalFeedback,
    string CommunicationFeedback,
    List<string> MissingPoints,
    List<string> Mistakes,
    List<string> Suggestions,
    string SuggestedImprovedAnswer
);

public record SubmitInterviewAnswerRequest(
    [Required] Guid SessionId,
    [Required] Guid QuestionId,
    [Required, MinLength(5)] string AnswerText
);
