using System.ComponentModel.DataAnnotations;
using Qyntra.Domain.Enums;

namespace Qyntra.Application.DTOs;

public record SkillCategoryDto(Guid Id, string Name, string Slug, string Description, string IconName, List<SkillDto> Skills);
public record SkillDto(Guid Id, Guid CategoryId, string CategoryName, string Name, string Slug, string Description, bool IsPopular);

public record AssessmentSummaryDto(
    Guid Id,
    Guid SkillId,
    string SkillName,
    string Title,
    string Description,
    string Difficulty,
    int DurationMinutes,
    int QuestionCount,
    int PassingPercentage,
    bool IsAIGenerated
);

public record StartAssessmentRequest(
    Guid? AssessmentId,
    Guid? SkillId,
    DifficultyLevel Difficulty = DifficultyLevel.Intermediate,
    int QuestionCount = 5,
    bool UseAI = false
);

public record AssessmentAttemptDetailDto(
    Guid AttemptId,
    Guid AssessmentId,
    string Title,
    string SkillName,
    string Difficulty,
    int DurationMinutes,
    DateTime StartedAt,
    string Status,
    List<AttemptQuestionDto> Questions
);

public record AttemptQuestionDto(
    Guid QuestionId,
    string QuestionText,
    string QuestionType,
    string Topic,
    int OrderIndex,
    int Points,
    List<QuestionOptionDto> Options,
    Guid? SelectedOptionId,
    string? ShortAnswerText,
    bool IsMarkedForReview
);

public record QuestionOptionDto(Guid Id, string OptionText, int OrderIndex);

public record SaveAnswerRequest(
    [Required] Guid AttemptId,
    [Required] Guid QuestionId,
    Guid? SelectedOptionId,
    string? ShortAnswerText,
    bool IsMarkedForReview
);

public record SubmitAssessmentRequest(
    [Required] Guid AttemptId,
    int TimeTakenSeconds,
    List<SaveAnswerRequest>? FinalAnswers
);

public record AssessmentResultDto(
    Guid AttemptId,
    string AssessmentTitle,
    string SkillName,
    string Difficulty,
    int TotalQuestions,
    int CorrectAnswers,
    int IncorrectAnswers,
    int UnansweredQuestions,
    double PercentageScore,
    int TimeTakenSeconds,
    bool Passed,
    DateTime CompletedAt,
    List<TopicPerformanceDto> TopicPerformance,
    AIWeaknessAnalysisDto? AIAnalysis,
    List<QuestionReviewDto> QuestionReviews,
    Guid? CertificateId
);

public record TopicPerformanceDto(string Topic, int Correct, int Total, double Percentage);

public record AIWeaknessAnalysisDto(
    List<string> StrongTopics,
    List<string> WeakTopics,
    List<string> KnowledgeGaps,
    List<string> RecommendedTopics,
    List<string> SuggestedResources
);

public record QuestionReviewDto(
    Guid QuestionId,
    string QuestionText,
    string Topic,
    string? SelectedAnswer,
    string CorrectAnswer,
    bool IsCorrect,
    string Explanation,
    string? AIEvaluationFeedback
);
