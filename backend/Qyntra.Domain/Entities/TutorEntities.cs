using Qyntra.Domain.Common;

namespace Qyntra.Domain.Entities;

public class TutorConversation : BaseEntity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = "New Chat";
    public string Mode { get; set; } = "learn"; // learn | coding | practice | exam | communication | notes
    public string Language { get; set; } = "hinglish"; // en | hi | hinglish
    public string Difficulty { get; set; } = "beginner"; // beginner | intermediate | advanced
    public string? Subject { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public ICollection<TutorMessage> Messages { get; set; } = new List<TutorMessage>();
}

public class TutorMessage : BaseEntity
{
    public Guid ConversationId { get; set; }
    public string Role { get; set; } = "user"; // user | assistant
    public string Content { get; set; } = string.Empty;
    public string Mode { get; set; } = "learn";
    public string? AttachmentName { get; set; }
    public string? AttachmentMimeType { get; set; }
    public long? AttachmentSizeBytes { get; set; }
    public bool HasImage { get; set; }
    public bool IsError { get; set; }

    public TutorConversation Conversation { get; set; } = null!;
}

public class TutorLearningProgress : BaseEntity
{
    public Guid UserId { get; set; }
    public string Topic { get; set; } = "General";
    public int QuestionsAsked { get; set; }
    public int PracticeCompleted { get; set; }
    public int PracticeCorrect { get; set; }
    public int PracticeIncorrect { get; set; }
    public double PracticeScore { get; set; }
    public DateTime LastStudiedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}
