using Qyntra.Domain.Common;

namespace Qyntra.Domain.Entities;

public class ConnectUserSetting : BaseEntity
{
    public Guid UserId { get; set; }
    public string? Handle { get; set; }
    public bool IsOnline { get; set; }
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
    public bool ShowLastSeen { get; set; } = true;
    public bool ShowOnlineStatus { get; set; } = true;

    public ApplicationUser User { get; set; } = null!;
}

public class ConnectConversation : BaseEntity
{
    public bool IsGroup { get; set; }
    public string? GroupName { get; set; }
    public string? GroupDescription { get; set; }
    public string? GroupAvatarUrl { get; set; }
    public Guid CreatedByUserId { get; set; }
    public string? LastMessageText { get; set; }
    public DateTime? LastMessageAt { get; set; }
    public Guid? LastMessageSenderId { get; set; }

    public ICollection<ConnectParticipant> Participants { get; set; } = new List<ConnectParticipant>();
    public ICollection<ConnectMessage> Messages { get; set; } = new List<ConnectMessage>();
}

public class ConnectParticipant : BaseEntity
{
    public Guid ConversationId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "Member"; // Member | Admin
    public bool IsPinned { get; set; }
    public bool IsArchived { get; set; }
    public DateTime? LastDeliveredAt { get; set; }
    public DateTime? LastReadAt { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    public ConnectConversation Conversation { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}

public class ConnectMessage : BaseEntity
{
    public Guid ConversationId { get; set; }
    public Guid SenderId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string MessageType { get; set; } = "text"; // text | image | video | audio | document
    public string? AttachmentUrl { get; set; }
    public string? AttachmentName { get; set; }
    public string? AttachmentMimeType { get; set; }
    public long? AttachmentSizeBytes { get; set; }
    public Guid? ReplyToMessageId { get; set; }
    public bool IsForwarded { get; set; }
    public bool IsEdited { get; set; }
    public DateTime? EditedAt { get; set; }
    public bool IsDeletedForEveryone { get; set; }
    public string ReactionsJson { get; set; } = "{}";

    public ConnectConversation Conversation { get; set; } = null!;
    public ApplicationUser Sender { get; set; } = null!;
}

public class ConnectBlockedUser : BaseEntity
{
    public Guid BlockerUserId { get; set; }
    public Guid BlockedUserId { get; set; }
    public string? Reason { get; set; }
}

public class ConnectReport : BaseEntity
{
    public Guid ReporterUserId { get; set; }
    public Guid? ReportedUserId { get; set; }
    public Guid? ConversationId { get; set; }
    public Guid? MessageId { get; set; }
    public string Reason { get; set; } = string.Empty;
}
