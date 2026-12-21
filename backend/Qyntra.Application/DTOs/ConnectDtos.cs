using System.ComponentModel.DataAnnotations;

namespace Qyntra.Application.DTOs;

public record ConnectUserProfileDto(
    Guid Id,
    string DisplayName,
    string Handle,
    string? AvatarUrl,
    string? Bio,
    string? CurrentRole,
    string? TargetRole,
    bool IsOnline,
    DateTime? LastSeenAt,
    bool IsBlockedByMe
);

public record ConnectPrivacyDto(
    bool ShowLastSeen,
    bool ShowOnlineStatus
);

public record UpdateConnectPrivacyRequest(
    bool ShowLastSeen,
    bool ShowOnlineStatus
);

public record ConnectHandleDto(
    string Handle,
    bool IsCustom
);

public record UpdateConnectHandleRequest(
    [Required, MinLength(3), MaxLength(24)] string Handle
);

public record StartDirectChatRequest(
    [Required] Guid TargetUserId
);

public record CreateGroupChatRequest(
    [Required, MinLength(2), MaxLength(80)] string GroupName,
    [MaxLength(300)] string? GroupDescription,
    List<Guid>? MemberIds
);

public record UpdateGroupRequest(
    [MaxLength(80)] string? GroupName,
    [MaxLength(300)] string? GroupDescription
);

public record UpdateConversationStateRequest(
    bool? IsPinned,
    bool? IsArchived
);

public record AddGroupMemberRequest(
    [Required] Guid UserId,
    string Role = "Member"
);

public record SendConnectMessageRequest(
    [MaxLength(4000)] string? Content,
    string MessageType = "text",
    Guid? ReplyToMessageId = null,
    bool IsForwarded = false
);

public record EditConnectMessageRequest(
    [Required, MaxLength(4000)] string Content
);

public record ReactMessageRequest(
    [Required, MaxLength(12)] string Emoji
);

public record ReportConnectRequest(
    Guid? ReportedUserId,
    Guid? ConversationId,
    Guid? MessageId,
    [Required, MinLength(3), MaxLength(500)] string Reason
);

public record ConnectParticipantDto(
    Guid UserId,
    string DisplayName,
    string Handle,
    string? AvatarUrl,
    string Role,
    bool IsOnline,
    DateTime? LastSeenAt,
    DateTime? LastReadAt
);

public record ConnectConversationDto(
    Guid Id,
    bool IsGroup,
    string Title,
    string? Description,
    string? AvatarUrl,
    Guid? PeerUserId,
    bool PeerIsOnline,
    DateTime? PeerLastSeenAt,
    string? LastMessageText,
    DateTime? LastMessageAt,
    Guid? LastMessageSenderId,
    int UnreadCount,
    bool IsPinned,
    bool IsArchived,
    bool IsBlocked,
    string MyRole,
    List<ConnectParticipantDto> Participants
);

public record ConnectReplyPreviewDto(
    Guid Id,
    string SenderName,
    string Content,
    string MessageType
);

public record ConnectMessageDto(
    Guid Id,
    Guid ConversationId,
    Guid SenderId,
    string SenderName,
    string? SenderAvatarUrl,
    string Content,
    string MessageType,
    string? AttachmentUrl,
    string? AttachmentName,
    string? AttachmentMimeType,
    long? AttachmentSizeBytes,
    ConnectReplyPreviewDto? ReplyTo,
    bool IsForwarded,
    bool IsEdited,
    bool IsDeletedForEveryone,
    Dictionary<string, List<Guid>> Reactions,
    string DeliveryStatus, // sent | delivered | read
    DateTime CreatedAt
);
