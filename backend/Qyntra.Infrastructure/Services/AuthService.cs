using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Qyntra.Application.DTOs;
using Qyntra.Application.Interfaces;
using Qyntra.Domain.Entities;
using Qyntra.Domain.Enums;
using Qyntra.Infrastructure.Data;

namespace Qyntra.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly QyntraDbContext _db;
    private readonly IConfiguration _config;
    private readonly IEmailService _email;

    public AuthService(UserManager<ApplicationUser> userManager, QyntraDbContext db, IConfiguration config, IEmailService email)
    {
        _userManager = userManager;
        _db = db;
        _config = config;
        _email = email;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ipAddress, string? userAgent)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing != null)
            throw new InvalidOperationException("An account with this email already exists.");

        // Only Student or Instructor can self-register; Admin is provisioned by Admins
        var allowedRole = request.Role.Equals("Instructor", StringComparison.OrdinalIgnoreCase) ? "Instructor" : "Student";

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim().ToLowerInvariant(),
            Email = request.Email.Trim().ToLowerInvariant(),
            FullName = request.FullName.Trim(),
            IsActive = true,
            EmailConfirmed = true // Auto-confirm in dev/demo; verification token endpoint also available
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, allowedRole);

        var profile = new UserProfile
        {
            UserId = user.Id,
            CurrentRole = allowedRole == "Instructor" ? "Technical Instructor" : "Learner",
            TargetRole = null,
            ExperienceLevel = "Beginner",
            DailyLearningMinutes = 45,
            LearningStreak = 1,
            LastActivityDate = DateTime.UtcNow
        };
        _db.UserProfiles.Add(profile);
        _db.Notifications.Add(new Notification
        {
            UserId = user.Id,
            Type = NotificationType.Account,
            Title = "Welcome to QYNTRA AI",
            Message = "Your account is ready. Take your first AI Skill Assessment to unlock personalized recommendations.",
            ActionUrl = "/dashboard/assessments"
        });
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Action = "Register",
            EntityName = "Users",
            EntityId = user.Id.ToString(),
            Details = $"Registered as {allowedRole}",
            IpAddress = ipAddress
        });
        await _db.SaveChangesAsync();

        return await IssueTokensAsync(user, allowedRole, profile, ipAddress, userAgent);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress, string? userAgent)
    {
        var user = await _userManager.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Email == request.Email.Trim().ToLowerInvariant());

        if (user == null || !user.IsActive)
            throw new UnauthorizedAccessException("Invalid credentials or account is deactivated.");

        var validPassword = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!validPassword)
            throw new UnauthorizedAccessException("Invalid email or password.");

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? "Student";

        if (role == "Admin")
        {
            var otp = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider);
            await _email.SendEmailAsync(
                user.Email!,
                "QYNTRA AI — Admin Login Verification Code",
                $"<p>Hello {user.FullName},</p><p>Your Admin login verification code is: <strong style='font-size:20px'>{otp}</strong></p><p>This code expires shortly. If you did not attempt to sign in, change your password immediately.</p>");

            _db.AuditLogs.Add(new AuditLog
            {
                UserId = user.Id,
                Action = "AdminOtpSent",
                EntityName = "Users",
                EntityId = user.Id.ToString(),
                IpAddress = ipAddress
            });
            await _db.SaveChangesAsync();

            return new AuthResponse(
                string.Empty,
                string.Empty,
                DateTime.UtcNow,
                MapUserDto(user, role, user.Profile),
                RequiresOtp: true,
                OtpMessage: _email.IsConfigured
                    ? $"Verification code sent to {user.Email}. Enter the 6-digit code to open Admin Console."
                    : $"SMTP not configured yet—use this dev verification code (configure Email:SmtpUser & Email:SmtpPass in appsettings.json for real Gmail delivery).",
                DevOtpPreview: _email.IsConfigured ? null : otp
            );
        }

        if (user.Profile != null)
        {
            var today = DateTime.UtcNow.Date;
            if (user.Profile.LastActivityDate?.Date == today.AddDays(-1))
                user.Profile.LearningStreak += 1;
            else if (user.Profile.LastActivityDate?.Date != today)
                user.Profile.LearningStreak = Math.Max(1, user.Profile.LearningStreak);
            user.Profile.LastActivityDate = DateTime.UtcNow;
        }

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Action = "Login",
            EntityName = "Users",
            EntityId = user.Id.ToString(),
            IpAddress = ipAddress
        });
        await _db.SaveChangesAsync();

        return await IssueTokensAsync(user, role, user.Profile, ipAddress, userAgent);
    }

    public async Task<AuthResponse> VerifyAdminOtpAsync(VerifyAdminOtpRequest request, string? ipAddress, string? userAgent)
    {
        var user = await _userManager.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Email == request.Email.Trim().ToLowerInvariant());

        if (user == null || !user.IsActive)
            throw new UnauthorizedAccessException("Invalid account or account is deactivated.");

        var validOtp = await _userManager.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider, request.Code.Trim());
        if (!validOtp)
            throw new UnauthorizedAccessException("Invalid or expired verification code.");

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? "Student";
        if (role != "Admin")
            throw new UnauthorizedAccessException("Admin role required.");

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Action = "AdminOtpVerified",
            EntityName = "Users",
            EntityId = user.Id.ToString(),
            IpAddress = ipAddress
        });
        await _db.SaveChangesAsync();

        return await IssueTokensAsync(user, role, user.Profile, ipAddress, userAgent);
    }

    public async Task<AuthResponse> RefreshTokenAsync(string refreshToken, string? ipAddress, string? userAgent)
    {
        var existing = await _db.RefreshTokens
            .Include(rt => rt.User)
            .ThenInclude(u => u.Profile)
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

        if (existing == null || !existing.IsActive || !existing.User.IsActive)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        existing.IsRevoked = true;
        existing.RevokedAt = DateTime.UtcNow;

        var roles = await _userManager.GetRolesAsync(existing.User);
        var role = roles.FirstOrDefault() ?? "Student";
        var response = await IssueTokensAsync(existing.User, role, existing.User.Profile, ipAddress, userAgent);
        existing.ReplacedByToken = response.RefreshToken;
        await _db.SaveChangesAsync();

        return response;
    }

    public async Task LogoutAsync(Guid userId, string? refreshToken)
    {
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var token = await _db.RefreshTokens.FirstOrDefaultAsync(rt => rt.UserId == userId && rt.Token == refreshToken);
            if (token != null)
            {
                token.IsRevoked = true;
                token.RevokedAt = DateTime.UtcNow;
            }
        }
        else
        {
            var activeTokens = await _db.RefreshTokens.Where(rt => rt.UserId == userId && !rt.IsRevoked).ToListAsync();
            foreach (var t in activeTokens)
            {
                t.IsRevoked = true;
                t.RevokedAt = DateTime.UtcNow;
            }
        }
        await _db.SaveChangesAsync();
    }

    public async Task<string> ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim().ToLowerInvariant());
        if (user == null)
            return "If an account exists for this email, a reset token has been generated.";

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        return token;
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim().ToLowerInvariant())
            ?? throw new KeyNotFoundException("User not found.");

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new KeyNotFoundException("User not found.");

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    public async Task VerifyEmailAsync(VerifyEmailRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim().ToLowerInvariant())
            ?? throw new KeyNotFoundException("User not found.");

        var result = await _userManager.ConfirmEmailAsync(user, request.Token);
        if (!result.Succeeded)
            throw new InvalidOperationException("Invalid email verification token.");
    }

    public async Task<UserDto> GetProfileAsync(Guid userId)
    {
        var user = await _userManager.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException("User not found.");

        var roles = await _userManager.GetRolesAsync(user);
        return MapUserDto(user, roles.FirstOrDefault() ?? "Student", user.Profile);
    }

    public async Task<UserDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request)
    {
        var user = await _userManager.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException("User not found.");

        user.FullName = request.FullName.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        if (user.Profile == null)
        {
            user.Profile = new UserProfile { UserId = user.Id };
            _db.UserProfiles.Add(user.Profile);
        }

        user.Profile.Bio = request.Bio;
        user.Profile.AvatarUrl = request.AvatarUrl;
        user.Profile.Location = request.Location;
        user.Profile.CurrentRole = request.CurrentRole;
        user.Profile.TargetRole = request.TargetRole;
        user.Profile.ExperienceLevel = request.ExperienceLevel;
        user.Profile.GithubUrl = request.GithubUrl;
        user.Profile.LinkedInUrl = request.LinkedInUrl;
        user.Profile.DailyLearningMinutes = request.DailyLearningMinutes;

        await _db.SaveChangesAsync();
        var roles = await _userManager.GetRolesAsync(user);
        return MapUserDto(user, roles.FirstOrDefault() ?? "Student", user.Profile);
    }

    private async Task<AuthResponse> IssueTokensAsync(ApplicationUser user, string role, UserProfile? profile, string? ipAddress, string? userAgent)
    {
        var jwtSection = _config.GetSection("Jwt");
        var secret = jwtSection["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured.");
        var issuer = jwtSection["Issuer"] ?? "QyntraAI";
        var audience = jwtSection["Audience"] ?? "QyntraAIClients";
        var accessMinutes = int.TryParse(jwtSection["AccessTokenMinutes"], out var m) ? m : 30;
        var refreshDays = int.TryParse(jwtSection["RefreshTokenDays"], out var d) ? d : 7;

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddMinutes(accessMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, role),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds
        );

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var refreshTokenValue = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenValue,
            ExpiresAt = DateTime.UtcNow.AddDays(refreshDays),
            CreatedByIp = ipAddress,
            UserAgent = userAgent
        });
        await _db.SaveChangesAsync();

        return new AuthResponse(accessToken, refreshTokenValue, expiresAt, MapUserDto(user, role, profile));
    }

    private static UserDto MapUserDto(ApplicationUser user, string role, UserProfile? profile) =>
        new(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            role,
            user.EmailConfirmed,
            user.IsActive,
            profile == null
                ? null
                : new UserProfileDto(
                    profile.Bio,
                    profile.AvatarUrl,
                    profile.Location,
                    profile.CurrentRole,
                    profile.TargetRole,
                    profile.ExperienceLevel,
                    profile.GithubUrl,
                    profile.LinkedInUrl,
                    profile.DailyLearningMinutes,
                    profile.LearningStreak,
                    profile.TotalLearningMinutes
                )
        );
}
