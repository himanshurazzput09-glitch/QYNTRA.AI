using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Qyntra.API.Hubs;
using Qyntra.Application.DTOs;
using Qyntra.Domain.Entities;
using Qyntra.Domain.Enums;
using Qyntra.Infrastructure.Data;

namespace Qyntra.API.Controllers;

[ApiController]
[Route("api/connect")]
[Authorize]
[EnableRateLimiting("connect")]
public class ConnectController : ControllerBase
{
    private readonly QyntraDbContext _db;
    private readonly IHubContext<ConnectHub> _hub;
    private readonly IWebHostEnvironment _env;

    private const long MaxUploadBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly HashSet<string> AllowedMimePrefixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp", "image/gif",
        "video/mp4", "video/webm",
        "audio/webm", "audio/ogg", "audio/mpeg", "audio/mp3", "audio/wav", "audio/mp4",
        "application/pdf", "text/plain",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/msword"
    };

    public ConnectController(QyntraDbContext db, IHubContext<ConnectHub> hub, IWebHostEnvironment env)
    {
        _db = db;
        _hub = hub;
        _env = env;
    }

    private Guid Me => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static string ResolveHandle(Guid id, string fullName, string? customHandle)
    {
        if (!string.IsNullOrWhiteSpace(customHandle))
            return $"@{customHandle.Trim().TrimStart('@').ToLowerInvariant()}";
        var slug = new string(fullName.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        if (slug.Length > 12) slug = slug[..12];
        if (string.IsNullOrEmpty(slug)) slug = "learner";
        return $"@{slug}_{id.ToString("N")[..4]}";
    }

    private static volatile bool _connectSchemaReady;

    private async Task EnsureHandleSchemaAsync()
    {
        if (_connectSchemaReady) return;
        try
        {
            await _db.Database.ExecuteSqlRawAsync(@"
                IF OBJECT_ID('ConnectUserSettings', 'U') IS NULL
                CREATE TABLE ConnectUserSettings (
                    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                    UserId UNIQUEIDENTIFIER NOT NULL UNIQUE,
                    Handle NVARCHAR(40) NULL,
                    IsOnline BIT NOT NULL DEFAULT 0,
                    LastSeenAt DATETIME2 NOT NULL,
                    ShowLastSeen BIT NOT NULL DEFAULT 1,
                    ShowOnlineStatus BIT NOT NULL DEFAULT 1,
                    CreatedAt DATETIME2 NOT NULL,
                    UpdatedAt DATETIME2 NOT NULL,
                    IsDeleted BIT NOT NULL DEFAULT 0,
                    DeletedAt DATETIME2 NULL
                );
                IF COL_LENGTH('ConnectUserSettings', 'Handle') IS NULL
                    ALTER TABLE ConnectUserSettings ADD Handle NVARCHAR(40) NULL;");
            _connectSchemaReady = true;
        }
        catch
        {
            // Ignore; query below will report exact error if DB schema is inaccessible
        }
    }

    [HttpGet("my-handle")]
    public async Task<ActionResult<ConnectHandleDto>> GetMyHandle()
    {
        await EnsureHandleSchemaAsync();
        var me = Me;
        var user = await _db.Users.AsNoTracking().FirstAsync(u => u.Id == me);
        var st = await _db.ConnectUserSettings.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(s => s.UserId == me && !s.IsDeleted);
        var isCustom = !string.IsNullOrWhiteSpace(st?.Handle);
        var handle = ResolveHandle(me, user.FullName, st?.Handle).TrimStart('@');
        return Ok(new ConnectHandleDto(handle, isCustom));
    }

    [HttpPut("my-handle")]
    public async Task<ActionResult<ConnectHandleDto>> UpdateMyHandle([FromBody] UpdateConnectHandleRequest req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Handle))
            return BadRequest(new { message = "Please enter a username (3–24 characters)." });

        var cleaned = req.Handle.Trim().TrimStart('@').ToLowerInvariant();
        if (cleaned.Length < 3 || cleaned.Length > 24 || !cleaned.All(c => char.IsLetterOrDigit(c) || c == '_'))
            return BadRequest(new { message = "Username must be 3–24 characters using only lowercase letters, numbers, or underscore (_)." });

        await EnsureHandleSchemaAsync();
        var me = Me;
        try
        {
            var taken = await _db.ConnectUserSettings.AsNoTracking()
                .AnyAsync(s => s.UserId != me && s.Handle != null && s.Handle.ToLower() == cleaned);
            if (taken)
                return Conflict(new { message = $"@{cleaned} is already taken. Try another unique username." });

            var st = await _db.ConnectUserSettings.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.UserId == me);
            if (st == null)
            {
                st = new ConnectUserSetting
                {
                    UserId = me,
                    Handle = cleaned,
                    LastSeenAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };
                _db.ConnectUserSettings.Add(st);
            }
            else
            {
                st.Handle = cleaned;
                st.IsDeleted = false;
                st.DeletedAt = null;
                st.UpdatedAt = DateTime.UtcNow;
            }
            await _db.SaveChangesAsync();
            return Ok(new ConnectHandleDto(cleaned, true));
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = $"Could not save @{cleaned}. It may already be taken—try another username." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Username save failed: {ex.GetBaseException().Message}" });
        }
    }

    private static Dictionary<string, List<Guid>> ParseReactions(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return JsonSerializer.Deserialize<Dictionary<string, List<Guid>>>(json) ?? new(); }
        catch { return new(); }
    }

    // ─── CONTACTS & PRIVACY (Never exposes private email/phone!) ───
    [HttpGet("users")]
    public async Task<ActionResult<List<ConnectUserProfileDto>>> SearchUsers([FromQuery] string? search)
    {
        var me = Me;
        var blockedIds = await _db.ConnectBlockedUsers
            .Where(b => b.BlockerUserId == me)
            .Select(b => b.BlockedUserId)
            .ToListAsync();

        var q = _db.Users.Include(u => u.Profile).AsNoTracking().Where(u => u.Id != me && u.IsActive);
        var term = (search ?? string.Empty).Trim().TrimStart('@').ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(term))
        {
            var matchedUserIdsByHandle = await _db.ConnectUserSettings.AsNoTracking()
                .Where(s => s.Handle != null && s.Handle.ToLower().Contains(term))
                .Select(s => s.UserId)
                .ToListAsync();

            q = q.Where(u => matchedUserIdsByHandle.Contains(u.Id) ||
                             u.FullName.ToLower().Contains(term) ||
                             (u.Profile != null && u.Profile.TargetRole != null && u.Profile.TargetRole.ToLower().Contains(term)) ||
                             (u.Profile != null && u.Profile.CurrentRole != null && u.Profile.CurrentRole.ToLower().Contains(term)));
        }

        var users = await q.OrderBy(u => u.FullName).Take(40).ToListAsync();
        var userIds = users.Select(u => u.Id).ToList();
        var settings = await _db.ConnectUserSettings.AsNoTracking()
            .Where(s => userIds.Contains(s.UserId))
            .ToDictionaryAsync(s => s.UserId);

        var result = users.Select(u =>
        {
            settings.TryGetValue(u.Id, out var st);
            var isOnline = st != null && st.ShowOnlineStatus && st.IsOnline;
            var lastSeen = st != null && st.ShowLastSeen ? st.LastSeenAt : (DateTime?)null;
            return new ConnectUserProfileDto(
                u.Id, u.FullName, ResolveHandle(u.Id, u.FullName, st?.Handle),
                u.Profile?.AvatarUrl, u.Profile?.Bio, u.Profile?.CurrentRole, u.Profile?.TargetRole,
                isOnline, lastSeen, blockedIds.Contains(u.Id));
        })
        .OrderByDescending(x => !string.IsNullOrEmpty(term) && x.Handle.TrimStart('@').Equals(term, StringComparison.OrdinalIgnoreCase))
        .ThenByDescending(x => !string.IsNullOrEmpty(term) && x.Handle.TrimStart('@').StartsWith(term, StringComparison.OrdinalIgnoreCase))
        .ThenBy(x => x.DisplayName)
        .ToList();

        return Ok(result);
    }

    [HttpGet("privacy")]
    public async Task<ActionResult<ConnectPrivacyDto>> GetPrivacy()
    {
        var st = await _db.ConnectUserSettings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == Me);
        return Ok(new ConnectPrivacyDto(st?.ShowLastSeen ?? true, st?.ShowOnlineStatus ?? true));
    }

    [HttpPut("privacy")]
    public async Task<ActionResult<ConnectPrivacyDto>> UpdatePrivacy([FromBody] UpdateConnectPrivacyRequest req)
    {
        var st = await _db.ConnectUserSettings.FirstOrDefaultAsync(s => s.UserId == Me);
        if (st == null)
        {
            st = new ConnectUserSetting { UserId = Me, ShowLastSeen = req.ShowLastSeen, ShowOnlineStatus = req.ShowOnlineStatus };
            _db.ConnectUserSettings.Add(st);
        }
        else
        {
            st.ShowLastSeen = req.ShowLastSeen;
            st.ShowOnlineStatus = req.ShowOnlineStatus;
            st.UpdatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
        return Ok(new ConnectPrivacyDto(st.ShowLastSeen, st.ShowOnlineStatus));
    }

    // ─── CONVERSATIONS & GROUPS ───
    [HttpGet("conversations")]
    public async Task<ActionResult<List<ConnectConversationDto>>> GetConversations()
    {
        var me = Me;
        var myParticipations = await _db.ConnectParticipants
            .Include(p => p.Conversation).ThenInclude(c => c.Participants).ThenInclude(cp => cp.User).ThenInclude(u => u.Profile)
            .Where(p => p.UserId == me)
            .AsNoTrackingWithIdentityResolution()
            .ToListAsync();

        var convIds = myParticipations.Select(p => p.ConversationId).ToList();
        var peerUserIds = myParticipations.SelectMany(p => p.Conversation.Participants.Select(cp => cp.UserId)).Distinct().ToList();
        var settings = await _db.ConnectUserSettings.AsNoTracking()
            .Where(s => peerUserIds.Contains(s.UserId))
            .ToDictionaryAsync(s => s.UserId);
        var blocked = await _db.ConnectBlockedUsers.AsNoTracking()
            .Where(b => b.BlockerUserId == me || b.BlockedUserId == me)
            .ToListAsync();

        var unreadCounts = await _db.ConnectMessages.AsNoTracking()
            .Where(m => convIds.Contains(m.ConversationId) && m.SenderId != me && !m.IsDeletedForEveryone)
            .Select(m => new { m.ConversationId, m.CreatedAt })
            .ToListAsync();

        var list = myParticipations.Select(mp =>
        {
            var c = mp.Conversation;
            var participants = c.Participants.Select(cp =>
            {
                settings.TryGetValue(cp.UserId, out var st);
                var online = st != null && st.ShowOnlineStatus && st.IsOnline;
                var seen = st != null && st.ShowLastSeen ? st.LastSeenAt : (DateTime?)null;
                return new ConnectParticipantDto(cp.UserId, cp.User.FullName, ResolveHandle(cp.UserId, cp.User.FullName, st?.Handle),
                    cp.User.Profile?.AvatarUrl, cp.Role, online, seen, cp.LastReadAt);
            }).ToList();

            var peer = c.IsGroup ? null : participants.FirstOrDefault(x => x.UserId != me);
            var isBlocked = !c.IsGroup && peer != null && blocked.Any(b =>
                (b.BlockerUserId == me && b.BlockedUserId == peer.UserId) ||
                (b.BlockerUserId == peer.UserId && b.BlockedUserId == me));

            var unread = unreadCounts.Count(u => u.ConversationId == c.Id && (mp.LastReadAt == null || u.CreatedAt > mp.LastReadAt));

            return new ConnectConversationDto(
                c.Id, c.IsGroup,
                c.IsGroup ? (c.GroupName ?? "Study Group") : (peer?.DisplayName ?? "QYNTRA User"),
                c.GroupDescription,
                c.IsGroup ? c.GroupAvatarUrl : peer?.AvatarUrl,
                peer?.UserId, peer?.IsOnline ?? false, peer?.LastSeenAt,
                c.LastMessageText, c.LastMessageAt ?? c.CreatedAt, c.LastMessageSenderId,
                unread, mp.IsPinned, mp.IsArchived, isBlocked, mp.Role, participants);
        })
        .OrderByDescending(x => x.IsPinned)
        .ThenByDescending(x => x.LastMessageAt)
        .ToList();

        return Ok(list);
    }

    [HttpPost("conversations/direct")]
    public async Task<ActionResult<ConnectConversationDto>> StartDirect([FromBody] StartDirectChatRequest req)
    {
        var me = Me;
        if (req.TargetUserId == me)
            return BadRequest(new { message = "You cannot start a chat with yourself." });

        var target = await _db.Users.Include(u => u.Profile).FirstOrDefaultAsync(u => u.Id == req.TargetUserId && u.IsActive);
        if (target == null) return NotFound(new { message = "User not found." });

        var existingId = await _db.ConnectConversations
            .Where(c => !c.IsGroup &&
                        c.Participants.Any(p => p.UserId == me) &&
                        c.Participants.Any(p => p.UserId == req.TargetUserId))
            .Select(c => c.Id)
            .FirstOrDefaultAsync();

        if (existingId != Guid.Empty)
        {
            var all = (await GetConversations()).Value!;
            return Ok(all.First(x => x.Id == existingId));
        }

        var conv = new ConnectConversation { IsGroup = false, CreatedByUserId = me };
        _db.ConnectConversations.Add(conv);
        _db.ConnectParticipants.AddRange(
            new ConnectParticipant { ConversationId = conv.Id, UserId = me, Role = "Member" },
            new ConnectParticipant { ConversationId = conv.Id, UserId = target.Id, Role = "Member" });
        await _db.SaveChangesAsync();

        var refreshed = (await GetConversations()).Value!;
        return Ok(refreshed.First(x => x.Id == conv.Id));
    }

    [HttpPost("conversations/group")]
    public async Task<ActionResult<ConnectConversationDto>> CreateGroup([FromBody] CreateGroupChatRequest req)
    {
        var me = Me;
        var conv = new ConnectConversation
        {
            IsGroup = true,
            GroupName = req.GroupName.Trim(),
            GroupDescription = req.GroupDescription?.Trim(),
            CreatedByUserId = me,
            LastMessageText = "Group created",
            LastMessageAt = DateTime.UtcNow
        };
        _db.ConnectConversations.Add(conv);
        _db.ConnectParticipants.Add(new ConnectParticipant { ConversationId = conv.Id, UserId = me, Role = "Admin" });

        var memberIds = (req.MemberIds ?? new()).Where(id => id != me).Distinct().ToList();
        var validIds = await _db.Users.Where(u => memberIds.Contains(u.Id) && u.IsActive).Select(u => u.Id).ToListAsync();
        foreach (var id in validIds)
            _db.ConnectParticipants.Add(new ConnectParticipant { ConversationId = conv.Id, UserId = id, Role = "Member" });

        await _db.SaveChangesAsync();

        foreach (var id in validIds)
        {
            await _hub.Clients.Group($"user:{id}").SendAsync("ConversationAdded", new { conversationId = conv.Id });
        }

        var refreshed = (await GetConversations()).Value!;
        return Ok(refreshed.First(x => x.Id == conv.Id));
    }

    [HttpPatch("conversations/{id:guid}")]
    public async Task<IActionResult> UpdateGroup(Guid id, [FromBody] UpdateGroupRequest req)
    {
        var part = await _db.ConnectParticipants.Include(p => p.Conversation)
            .FirstOrDefaultAsync(p => p.ConversationId == id && p.UserId == Me);
        if (part == null || !part.Conversation.IsGroup) return NotFound();
        if (part.Role != "Admin") return Forbid();

        if (!string.IsNullOrWhiteSpace(req.GroupName)) part.Conversation.GroupName = req.GroupName.Trim();
        if (req.GroupDescription != null) part.Conversation.GroupDescription = req.GroupDescription.Trim();
        part.Conversation.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Group updated." });
    }

    [HttpPatch("conversations/{id:guid}/state")]
    public async Task<IActionResult> UpdateState(Guid id, [FromBody] UpdateConversationStateRequest req)
    {
        var part = await _db.ConnectParticipants.FirstOrDefaultAsync(p => p.ConversationId == id && p.UserId == Me);
        if (part == null) return NotFound();
        if (req.IsPinned.HasValue) part.IsPinned = req.IsPinned.Value;
        if (req.IsArchived.HasValue) part.IsArchived = req.IsArchived.Value;
        part.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Conversation state updated." });
    }

    [HttpPost("conversations/{id:guid}/members")]
    public async Task<IActionResult> AddMember(Guid id, [FromBody] AddGroupMemberRequest req)
    {
        var mePart = await _db.ConnectParticipants.Include(p => p.Conversation)
            .FirstOrDefaultAsync(p => p.ConversationId == id && p.UserId == Me);
        if (mePart == null || !mePart.Conversation.IsGroup) return NotFound();
        if (mePart.Role != "Admin") return Forbid();

        var existing = await _db.ConnectParticipants.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.ConversationId == id && p.UserId == req.UserId);
        if (existing != null)
        {
            existing.IsDeleted = false;
            existing.DeletedAt = null;
            existing.Role = req.Role == "Admin" ? "Admin" : "Member";
        }
        else
        {
            _db.ConnectParticipants.Add(new ConnectParticipant
            {
                ConversationId = id,
                UserId = req.UserId,
                Role = req.Role == "Admin" ? "Admin" : "Member"
            });
        }
        await _db.SaveChangesAsync();
        await _hub.Clients.Group($"user:{req.UserId}").SendAsync("ConversationAdded", new { conversationId = id });
        return Ok(new { message = "Member added." });
    }

    [HttpDelete("conversations/{id:guid}/members/{memberId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid memberId)
    {
        var mePart = await _db.ConnectParticipants.Include(p => p.Conversation)
            .FirstOrDefaultAsync(p => p.ConversationId == id && p.UserId == Me);
        if (mePart == null || !mePart.Conversation.IsGroup) return NotFound();
        if (mePart.Role != "Admin" && memberId != Me) return Forbid();

        var target = await _db.ConnectParticipants.FirstOrDefaultAsync(p => p.ConversationId == id && p.UserId == memberId);
        if (target == null) return NotFound();
        target.IsDeleted = true;
        target.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Member removed." });
    }

    [HttpDelete("conversations/{id:guid}")]
    public async Task<IActionResult> LeaveOrDeleteConversation(Guid id)
    {
        var part = await _db.ConnectParticipants.Include(p => p.Conversation)
            .FirstOrDefaultAsync(p => p.ConversationId == id && p.UserId == Me);
        if (part == null) return NotFound();

        part.IsDeleted = true;
        part.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { message = part.Conversation.IsGroup ? "Left group." : "Conversation deleted." });
    }

    // ─── MESSAGES, ATTACHMENTS, REACTIONS & READ RECEIPTS ───
    [HttpGet("conversations/{id:guid}/messages")]
    public async Task<ActionResult<List<ConnectMessageDto>>> GetMessages(Guid id)
    {
        var me = Me;
        var myPart = await _db.ConnectParticipants.FirstOrDefaultAsync(p => p.ConversationId == id && p.UserId == me);
        if (myPart == null) return Forbid();

        myPart.LastDeliveredAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var otherParticipants = await _db.ConnectParticipants.AsNoTracking()
            .Where(p => p.ConversationId == id && p.UserId != me)
            .ToListAsync();

        var messages = await _db.ConnectMessages
            .Include(m => m.Sender).ThenInclude(u => u.Profile)
            .Where(m => m.ConversationId == id)
            .OrderBy(m => m.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        var byId = messages.ToDictionary(m => m.Id);

        var result = messages.Select(m => MapMessage(m, me, otherParticipants, byId)).ToList();
        return Ok(result);
    }

    [HttpPost("conversations/{id:guid}/messages")]
    public async Task<ActionResult<ConnectMessageDto>> SendMessage(Guid id, [FromBody] SendConnectMessageRequest req)
    {
        var me = Me;
        var myPart = await _db.ConnectParticipants.Include(p => p.Conversation)
            .FirstOrDefaultAsync(p => p.ConversationId == id && p.UserId == me);
        if (myPart == null) return Forbid();

        if (!myPart.Conversation.IsGroup)
        {
            var peerId = await _db.ConnectParticipants.Where(p => p.ConversationId == id && p.UserId != me)
                .Select(p => p.UserId).FirstOrDefaultAsync();
            var isBlocked = await _db.ConnectBlockedUsers.AnyAsync(b =>
                (b.BlockerUserId == me && b.BlockedUserId == peerId) ||
                (b.BlockerUserId == peerId && b.BlockedUserId == me));
            if (isBlocked) return BadRequest(new { message = "Messaging is blocked between these accounts." });
        }

        var content = (req.Content ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(content))
            return BadRequest(new { message = "Message cannot be empty." });

        var msg = new ConnectMessage
        {
            ConversationId = id,
            SenderId = me,
            Content = content,
            MessageType = "text",
            ReplyToMessageId = req.ReplyToMessageId,
            IsForwarded = req.IsForwarded
        };
        _db.ConnectMessages.Add(msg);
        myPart.Conversation.LastMessageText = content.Length > 80 ? content[..77] + "..." : content;
        myPart.Conversation.LastMessageAt = DateTime.UtcNow;
        myPart.Conversation.LastMessageSenderId = me;
        myPart.LastReadAt = DateTime.UtcNow;

        var otherParts = await _db.ConnectParticipants.Where(p => p.ConversationId == id && p.UserId != me).ToListAsync();
        foreach (var op in otherParts)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = op.UserId,
                Type = NotificationType.Account,
                Title = myPart.Conversation.IsGroup ? $"New message in {myPart.Conversation.GroupName}" : "New message on QYNTRA Connect",
                Message = myPart.Conversation.LastMessageText ?? "New message",
                ActionUrl = "/dashboard/connect"
            });
        }
        await _db.SaveChangesAsync();

        var loaded = await _db.ConnectMessages.Include(m => m.Sender).ThenInclude(u => u.Profile).FirstAsync(m => m.Id == msg.Id);
        var dto = MapMessage(loaded, me, otherParts, new Dictionary<Guid, ConnectMessage>());

        await _hub.Clients.Group($"conv:{id}").SendAsync("ReceiveMessage", dto);
        foreach (var op in otherParts)
            await _hub.Clients.Group($"user:{op.UserId}").SendAsync("ReceiveMessage", dto);

        return Ok(dto);
    }

    [HttpPost("conversations/{id:guid}/upload")]
    [RequestSizeLimit(MaxUploadBytes)]
    public async Task<ActionResult<ConnectMessageDto>> UploadAttachment(Guid id, IFormFile file, [FromForm] string? caption, [FromForm] Guid? replyToMessageId)
    {
        var me = Me;
        var myPart = await _db.ConnectParticipants.Include(p => p.Conversation)
            .FirstOrDefaultAsync(p => p.ConversationId == id && p.UserId == me);
        if (myPart == null) return Forbid();
        if (file == null || file.Length == 0) return BadRequest(new { message = "No file selected." });
        if (file.Length > MaxUploadBytes) return BadRequest(new { message = "File size must be 10 MB or less." });
        if (!AllowedMimePrefixes.Contains(file.ContentType))
            return BadRequest(new { message = "File type not allowed. Upload images, MP4/WebM video, voice audio, PDF, or DOC/TXT." });

        var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath) ? Path.Combine(_env.ContentRootPath, "wwwroot") : _env.WebRootPath;
        var uploadDir = Path.Combine(webRoot, "uploads", "connect");
        Directory.CreateDirectory(uploadDir);

        var safeExt = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(safeExt) || safeExt.Length > 10) safeExt = ".bin";
        var storedName = $"{Guid.NewGuid():N}{safeExt}";
        var fullPath = Path.Combine(uploadDir, storedName);

        using (var fs = System.IO.File.Create(fullPath))
            await file.CopyToAsync(fs);

        var msgType = file.ContentType.StartsWith("image/") ? "image"
            : file.ContentType.StartsWith("video/") ? "video"
            : file.ContentType.StartsWith("audio/") ? "audio"
            : "document";

        var relativeUrl = $"/uploads/connect/{storedName}";
        var label = !string.IsNullOrWhiteSpace(caption) ? caption.Trim() : Path.GetFileName(file.FileName);

        var msg = new ConnectMessage
        {
            ConversationId = id,
            SenderId = me,
            Content = label,
            MessageType = msgType,
            AttachmentUrl = relativeUrl,
            AttachmentName = Path.GetFileName(file.FileName),
            AttachmentMimeType = file.ContentType,
            AttachmentSizeBytes = file.Length,
            ReplyToMessageId = replyToMessageId
        };
        _db.ConnectMessages.Add(msg);
        myPart.Conversation.LastMessageText = $"[{msgType.ToUpperInvariant()}] {msg.AttachmentName}";
        myPart.Conversation.LastMessageAt = DateTime.UtcNow;
        myPart.Conversation.LastMessageSenderId = me;
        myPart.LastReadAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var loaded = await _db.ConnectMessages.Include(m => m.Sender).ThenInclude(u => u.Profile).FirstAsync(m => m.Id == msg.Id);
        var otherParts = await _db.ConnectParticipants.Where(p => p.ConversationId == id && p.UserId != me).ToListAsync();
        var dto = MapMessage(loaded, me, otherParts, new Dictionary<Guid, ConnectMessage>());

        await _hub.Clients.Group($"conv:{id}").SendAsync("ReceiveMessage", dto);
        foreach (var op in otherParts)
            await _hub.Clients.Group($"user:{op.UserId}").SendAsync("ReceiveMessage", dto);

        return Ok(dto);
    }

    [HttpPatch("messages/{messageId:guid}")]
    public async Task<ActionResult<ConnectMessageDto>> EditMessage(Guid messageId, [FromBody] EditConnectMessageRequest req)
    {
        var msg = await _db.ConnectMessages.Include(m => m.Sender).ThenInclude(u => u.Profile)
            .FirstOrDefaultAsync(m => m.Id == messageId && m.SenderId == Me);
        if (msg == null) return NotFound();
        if (msg.IsDeletedForEveryone) return BadRequest(new { message = "Cannot edit a deleted message." });

        msg.Content = req.Content.Trim();
        msg.IsEdited = true;
        msg.EditedAt = DateTime.UtcNow;
        msg.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var otherParts = await _db.ConnectParticipants.Where(p => p.ConversationId == msg.ConversationId && p.UserId != Me).ToListAsync();
        var dto = MapMessage(msg, Me, otherParts, new Dictionary<Guid, ConnectMessage>());
        await _hub.Clients.Group($"conv:{msg.ConversationId}").SendAsync("MessageUpdated", dto);
        return Ok(dto);
    }

    [HttpDelete("messages/{messageId:guid}")]
    public async Task<IActionResult> DeleteMessage(Guid messageId)
    {
        var msg = await _db.ConnectMessages.Include(m => m.Sender).ThenInclude(u => u.Profile)
            .FirstOrDefaultAsync(m => m.Id == messageId && m.SenderId == Me);
        if (msg == null) return NotFound();

        msg.IsDeletedForEveryone = true;
        msg.Content = "This message was deleted.";
        msg.AttachmentUrl = null;
        msg.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var otherParts = await _db.ConnectParticipants.Where(p => p.ConversationId == msg.ConversationId && p.UserId != Me).ToListAsync();
        var dto = MapMessage(msg, Me, otherParts, new Dictionary<Guid, ConnectMessage>());
        await _hub.Clients.Group($"conv:{msg.ConversationId}").SendAsync("MessageUpdated", dto);
        return Ok(dto);
    }

    [HttpPost("messages/{messageId:guid}/react")]
    public async Task<ActionResult<ConnectMessageDto>> ReactMessage(Guid messageId, [FromBody] ReactMessageRequest req)
    {
        var me = Me;
        var msg = await _db.ConnectMessages.Include(m => m.Sender).ThenInclude(u => u.Profile)
            .FirstOrDefaultAsync(m => m.Id == messageId);
        if (msg == null) return NotFound();

        var isMember = await _db.ConnectParticipants.AnyAsync(p => p.ConversationId == msg.ConversationId && p.UserId == me);
        if (!isMember) return Forbid();

        var reactions = ParseReactions(msg.ReactionsJson);
        if (!reactions.TryGetValue(req.Emoji, out var users))
        {
            users = new List<Guid>();
            reactions[req.Emoji] = users;
        }
        if (users.Contains(me)) users.Remove(me);
        else users.Add(me);
        if (users.Count == 0) reactions.Remove(req.Emoji);

        msg.ReactionsJson = JsonSerializer.Serialize(reactions);
        msg.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var otherParts = await _db.ConnectParticipants.Where(p => p.ConversationId == msg.ConversationId && p.UserId != me).ToListAsync();
        var dto = MapMessage(msg, me, otherParts, new Dictionary<Guid, ConnectMessage>());
        await _hub.Clients.Group($"conv:{msg.ConversationId}").SendAsync("MessageUpdated", dto);
        return Ok(dto);
    }

    [HttpPost("conversations/{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        var me = Me;
        var part = await _db.ConnectParticipants.FirstOrDefaultAsync(p => p.ConversationId == id && p.UserId == me);
        if (part == null) return Forbid();

        var now = DateTime.UtcNow;
        part.LastReadAt = now;
        part.LastDeliveredAt = now;
        await _db.SaveChangesAsync();

        await _hub.Clients.Group($"conv:{id}").SendAsync("ReadReceipt", new { conversationId = id, userId = me, readAt = now });
        return Ok(new { readAt = now });
    }

    // ─── BLOCK & REPORT ───
    [HttpPost("block/{targetUserId:guid}")]
    public async Task<IActionResult> BlockUser(Guid targetUserId)
    {
        if (targetUserId == Me) return BadRequest();
        var exists = await _db.ConnectBlockedUsers.AnyAsync(b => b.BlockerUserId == Me && b.BlockedUserId == targetUserId);
        if (!exists)
        {
            _db.ConnectBlockedUsers.Add(new ConnectBlockedUser { BlockerUserId = Me, BlockedUserId = targetUserId });
            await _db.SaveChangesAsync();
        }
        return Ok(new { message = "User blocked." });
    }

    [HttpDelete("block/{targetUserId:guid}")]
    public async Task<IActionResult> UnblockUser(Guid targetUserId)
    {
        var row = await _db.ConnectBlockedUsers.FirstOrDefaultAsync(b => b.BlockerUserId == Me && b.BlockedUserId == targetUserId);
        if (row != null)
        {
            row.IsDeleted = true;
            row.DeletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        return Ok(new { message = "User unblocked." });
    }

    [HttpPost("report")]
    public async Task<IActionResult> Report([FromBody] ReportConnectRequest req)
    {
        _db.ConnectReports.Add(new ConnectReport
        {
            ReporterUserId = Me,
            ReportedUserId = req.ReportedUserId,
            ConversationId = req.ConversationId,
            MessageId = req.MessageId,
            Reason = req.Reason.Trim()
        });
        await _db.SaveChangesAsync();
        return Ok(new { message = "Report submitted. Thank you for keeping QYNTRA Connect safe." });
    }

    private static ConnectMessageDto MapMessage(
        ConnectMessage m, Guid viewerId, List<ConnectParticipant> otherParts, Dictionary<Guid, ConnectMessage> byId)
    {
        string status = "sent";
        if (m.SenderId == viewerId && otherParts.Count > 0)
        {
            if (otherParts.Any(p => p.LastReadAt.HasValue && p.LastReadAt.Value >= m.CreatedAt))
                status = "read";
            else if (otherParts.Any(p => p.LastDeliveredAt.HasValue && p.LastDeliveredAt.Value >= m.CreatedAt))
                status = "delivered";
        }

        ConnectReplyPreviewDto? reply = null;
        if (m.ReplyToMessageId.HasValue && byId.TryGetValue(m.ReplyToMessageId.Value, out var orig))
        {
            reply = new ConnectReplyPreviewDto(orig.Id, orig.Sender.FullName, orig.IsDeletedForEveryone ? "Deleted message" : orig.Content, orig.MessageType);
        }

        return new ConnectMessageDto(
            m.Id, m.ConversationId, m.SenderId, m.Sender.FullName, m.Sender.Profile?.AvatarUrl,
            m.IsDeletedForEveryone ? "This message was deleted." : m.Content,
            m.MessageType, m.AttachmentUrl, m.AttachmentName, m.AttachmentMimeType, m.AttachmentSizeBytes,
            reply, m.IsForwarded, m.IsEdited, m.IsDeletedForEveryone,
            ParseReactions(m.ReactionsJson), status, m.CreatedAt);
    }
}
