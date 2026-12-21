using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Qyntra.Domain.Entities;
using Qyntra.Infrastructure.Data;

namespace Qyntra.API.Hubs;

[Authorize]
public class ConnectHub : Hub
{
    private static readonly ConcurrentDictionary<Guid, int> UserConnections = new();
    private readonly QyntraDbContext _db;

    public ConnectHub(QyntraDbContext db) => _db = db;

    private Guid? CurrentUserId
    {
        get
        {
            var raw = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public override async Task OnConnectedAsync()
    {
        if (CurrentUserId is Guid uid)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{uid}");
            UserConnections.AddOrUpdate(uid, 1, (_, c) => c + 1);

            var setting = await _db.ConnectUserSettings.FirstOrDefaultAsync(s => s.UserId == uid);
            if (setting == null)
            {
                setting = new ConnectUserSetting { UserId = uid, IsOnline = true, LastSeenAt = DateTime.UtcNow };
                _db.ConnectUserSettings.Add(setting);
            }
            else
            {
                setting.IsOnline = true;
                setting.LastSeenAt = DateTime.UtcNow;
                setting.UpdatedAt = DateTime.UtcNow;
            }
            await _db.SaveChangesAsync();

            if (setting.ShowOnlineStatus)
            {
                await Clients.Others.SendAsync("PresenceChanged", new { userId = uid, isOnline = true, lastSeenAt = setting.ShowLastSeen ? setting.LastSeenAt : (DateTime?)null });
            }
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (CurrentUserId is Guid uid)
        {
            var remaining = UserConnections.AddOrUpdate(uid, 0, (_, c) => Math.Max(0, c - 1));
            if (remaining == 0)
            {
                var setting = await _db.ConnectUserSettings.FirstOrDefaultAsync(s => s.UserId == uid);
                if (setting != null)
                {
                    setting.IsOnline = false;
                    setting.LastSeenAt = DateTime.UtcNow;
                    setting.UpdatedAt = DateTime.UtcNow;
                    await _db.SaveChangesAsync();

                    await Clients.Others.SendAsync("PresenceChanged", new { userId = uid, isOnline = false, lastSeenAt = setting.ShowLastSeen ? setting.LastSeenAt : (DateTime?)null });
                }
            }
        }
        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinConversation(Guid conversationId)
    {
        if (CurrentUserId is not Guid uid) return;
        var isMember = await _db.ConnectParticipants.AnyAsync(p => p.ConversationId == conversationId && p.UserId == uid);
        if (isMember)
            await Groups.AddToGroupAsync(Context.ConnectionId, $"conv:{conversationId}");
    }

    public async Task LeaveConversation(Guid conversationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"conv:{conversationId}");
    }

    public async Task SendTyping(Guid conversationId, bool isTyping)
    {
        if (CurrentUserId is not Guid uid) return;
        var member = await _db.ConnectParticipants
            .Include(p => p.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ConversationId == conversationId && p.UserId == uid);
        if (member == null) return;

        await Clients.OthersInGroup($"conv:{conversationId}").SendAsync("TypingStatus", new
        {
            conversationId,
            userId = uid,
            userName = member.User.FullName,
            isTyping
        });
    }
}
