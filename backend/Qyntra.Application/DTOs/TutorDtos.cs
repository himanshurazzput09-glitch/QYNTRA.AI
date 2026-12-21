using System.ComponentModel.DataAnnotations;

namespace Qyntra.Application.DTOs;

public record TutorStatusDto(
    bool AiConfigured,
    string Provider,
    string Model,
    int DailyUsed,
    int DailyLimit,
    bool IsFreeForAllStudents,
    string? ConfigNotice
);

public record CreateTutorConversationRequest(
    string? Title,
    string Mode = "learn",
    string Language = "hinglish",
    string Difficulty = "beginner",
    string? Subject = null
);

public record UpdateTutorConversationRequest(
    string? Title,
    string? Mode,
    string? Language,
    string? Difficulty,
    string? Subject
);

public record TutorConversationDto(
    Guid Id,
    string Title,
    string Mode,
    string Language,
    string Difficulty,
    string? Subject,
    int MessageCount,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record TutorMessageDto(
    Guid Id,
    Guid ConversationId,
    string Role,
    string Content,
    string Mode,
    string? AttachmentName,
    string? AttachmentMimeType,
    long? AttachmentSizeBytes,
    bool HasImage,
    bool IsError,
    DateTime CreatedAt
);

public record TutorConversationDetailDto(
    Guid Id,
    string Title,
    string Mode,
    string Language,
    string Difficulty,
    string? Subject,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<TutorMessageDto> Messages
);

public record SendTutorMessageRequest(
    [MaxLength(6000)] string Content,
    string? Mode = null,
    string? Language = null,
    string? Difficulty = null,
    string? Subject = null
);

public record SendTutorMessageResponse(
    TutorConversationDto Conversation,
    TutorMessageDto UserMessage,
    TutorMessageDto AssistantMessage,
    int DailyUsed,
    int DailyLimit
);

public record RecordTutorPracticeRequest(
    [Required, MaxLength(120)] string Topic,
    bool IsCorrect
);

public record TutorTopicProgressDto(
    string Topic,
    int QuestionsAsked,
    int PracticeCompleted,
    int PracticeCorrect,
    int PracticeIncorrect,
    double PracticeScore,
    DateTime LastStudiedAt
);

public record TutorLearningDashboardDto(
    int TotalQuestionsAsked,
    int TopicsStudied,
    int PracticeQuestionsCompleted,
    int PracticeCorrect,
    int PracticeIncorrect,
    double OverallPracticeAccuracy,
    int DailyStreak,
    int DailyUsed,
    int DailyLimit,
    List<TutorTopicProgressDto> RecentlyStudied,
    List<string> RecommendedNextTopics,
    List<WeeklyActivityPointDto> LearningActivity
);

public record AdminTutorAnalyticsDto(
    int TotalTutorUsers,
    int DailyActiveUsers,
    int TotalQuestions,
    int TotalConversations,
    int ErrorCount,
    string ModelConfigured,
    bool AiApiKeyConfigured,
    int DailyMessageLimitPerUser,
    List<TutorSubjectStatDto> PopularSubjects,
    List<TutorDailyTrendDto> UsageTrends
);

public record TutorSubjectStatDto(string Subject, int Count);
public record TutorDailyTrendDto(string Date, int Questions, int ActiveUsers);
