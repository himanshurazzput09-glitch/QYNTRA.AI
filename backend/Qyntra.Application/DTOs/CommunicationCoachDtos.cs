using System.ComponentModel.DataAnnotations;

namespace Qyntra.Application.DTOs;

public record CoachStatusDto(
    bool AiConfigured,
    string Model,
    int DailyUsed,
    int DailyLimit,
    bool IsFreeForAllStudents,
    string? ConfigNotice
);

public record StartCoachSessionRequest(
    [Required] string Mode,
    [Required, MaxLength(160)] string Topic,
    string Level = "beginner",
    string Language = "hinglish",
    string? TargetSkills = null
);

public record SendCoachTurnRequest(
    [Required, MaxLength(4000)] string Text,
    bool WasVoiceInput = false,
    int ElapsedSeconds = 0
);

public record CompleteCoachSessionRequest(
    int DurationSeconds = 0
);

public record CoachTurnDto(
    Guid Id,
    Guid SessionId,
    string Role,
    string OriginalText,
    string? CorrectedText,
    bool HasCorrection,
    string? MistakeExplanation,
    List<string> VocabularyTips,
    List<string> PracticeExamples,
    string? PronunciationTip,
    string? FluencyNote,
    string? NextExercise,
    double? GrammarEstimate,
    bool WasVoiceInput,
    int WordCount,
    bool IsError,
    DateTime CreatedAt
);

public record CoachSessionDto(
    Guid Id,
    string Mode,
    string Topic,
    string Level,
    string Language,
    string Status,
    int DurationSeconds,
    int TurnsCount,
    int VocabularyCount,
    double GrammarEstimateAvg,
    string? FeedbackSummary,
    DateTime CreatedAt,
    DateTime? CompletedAt
);

public record CoachSessionDetailDto(
    CoachSessionDto Session,
    List<CoachTurnDto> Turns
);

public record SendCoachTurnResponse(
    CoachSessionDto Session,
    CoachTurnDto UserTurn,
    CoachTurnDto CoachTurn,
    int DailyUsed,
    int DailyLimit
);

public record CoachProgressDashboardDto(
    int TotalSessions,
    int CompletedSessions,
    int TotalSpeakingSeconds,
    int TotalWordsSpoken,
    int VocabularyLearned,
    double AvgGrammarEstimate,
    int SpeakingStreak,
    int DailyUsed,
    int DailyLimit,
    List<CoachSessionDto> RecentSessions,
    List<WeeklyActivityPointDto> WeeklyPractice
);
