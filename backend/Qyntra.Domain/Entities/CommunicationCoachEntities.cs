using Qyntra.Domain.Common;

namespace Qyntra.Domain.Entities;

public class CommunicationSession : BaseEntity
{
    public Guid UserId { get; set; }
    public string Mode { get; set; } = "conversation"; // conversation | voice | pronunciation | grammar | confidence | interview | public_speaking
    public string Topic { get; set; } = "Introducing Yourself";
    public string Level { get; set; } = "beginner"; // beginner | intermediate | advanced
    public string Language { get; set; } = "hinglish"; // en | hi | hinglish
    public string Status { get; set; } = "Active"; // Active | Completed
    public int DurationSeconds { get; set; }
    public int TurnsCount { get; set; }
    public int VocabularyCount { get; set; }
    public double GrammarEstimateAvg { get; set; }
    public string? FeedbackSummary { get; set; }
    public DateTime? CompletedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public ICollection<CommunicationTurn> Turns { get; set; } = new List<CommunicationTurn>();
}

public class CommunicationTurn : BaseEntity
{
    public Guid SessionId { get; set; }
    public string Role { get; set; } = "user"; // user | coach
    public string OriginalText { get; set; } = string.Empty;
    public string? CorrectedText { get; set; }
    public bool HasCorrection { get; set; }
    public string? MistakeExplanation { get; set; }
    public string? VocabularyTipsJson { get; set; }
    public string? PracticeExamplesJson { get; set; }
    public string? PronunciationTip { get; set; }
    public string? FluencyNote { get; set; }
    public string? NextExercise { get; set; }
    public double? GrammarEstimate { get; set; }
    public bool WasVoiceInput { get; set; }
    public int WordCount { get; set; }
    public bool IsError { get; set; }

    public CommunicationSession Session { get; set; } = null!;
}
