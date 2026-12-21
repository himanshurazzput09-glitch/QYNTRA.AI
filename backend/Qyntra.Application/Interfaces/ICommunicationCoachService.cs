using Qyntra.Application.DTOs;

namespace Qyntra.Application.Interfaces;

public interface ICommunicationCoachService
{
    Task<CoachStatusDto> GetStatusAsync(Guid userId);
    Task<List<CoachSessionDto>> GetSessionsAsync(Guid userId);
    Task<CoachSessionDetailDto> GetSessionAsync(Guid userId, Guid sessionId);
    Task<CoachSessionDetailDto> StartSessionAsync(Guid userId, StartCoachSessionRequest request, CancellationToken ct = default);
    Task<SendCoachTurnResponse> SendTurnAsync(Guid userId, Guid sessionId, SendCoachTurnRequest request, CancellationToken ct = default);
    Task<CoachSessionDto> CompleteSessionAsync(Guid userId, Guid sessionId, CompleteCoachSessionRequest request, CancellationToken ct = default);
    Task DeleteSessionAsync(Guid userId, Guid sessionId);
    Task<CoachProgressDashboardDto> GetProgressAsync(Guid userId);
}
