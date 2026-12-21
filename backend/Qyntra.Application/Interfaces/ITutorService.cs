using Qyntra.Application.DTOs;

namespace Qyntra.Application.Interfaces;

public interface ITutorService
{
    Task<TutorStatusDto> GetStatusAsync(Guid userId);
    Task<List<TutorConversationDto>> GetConversationsAsync(Guid userId);
    Task<TutorConversationDetailDto> GetConversationAsync(Guid userId, Guid conversationId);
    Task<TutorConversationDto> CreateConversationAsync(Guid userId, CreateTutorConversationRequest request);
    Task<TutorConversationDto> UpdateConversationAsync(Guid userId, Guid conversationId, UpdateTutorConversationRequest request);
    Task DeleteConversationAsync(Guid userId, Guid conversationId);
    Task ClearConversationMessagesAsync(Guid userId, Guid conversationId);

    Task<SendTutorMessageResponse> SendMessageAsync(
        Guid userId,
        Guid conversationId,
        SendTutorMessageRequest request,
        byte[]? imageBytes,
        string? imageMimeType,
        string? imageFileName,
        CancellationToken ct = default);

    IAsyncEnumerable<string> StreamMessageAsync(
        Guid userId,
        Guid conversationId,
        SendTutorMessageRequest request,
        byte[]? imageBytes,
        string? imageMimeType,
        string? imageFileName,
        CancellationToken ct = default);

    Task<TutorMessageDto> RegenerateMessageAsync(Guid userId, Guid assistantMessageId, CancellationToken ct = default);
    Task<TutorLearningDashboardDto> GetLearningDashboardAsync(Guid userId);
    Task<TutorTopicProgressDto> RecordPracticeResultAsync(Guid userId, RecordTutorPracticeRequest request);
    Task<AdminTutorAnalyticsDto> GetAdminAnalyticsAsync();
}
