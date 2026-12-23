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

        var email = request.Email.Trim().ToLowerInvariant();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            IsActive = true,
            EmailConfirmed = false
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

        var otp = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider);
        await _email.SendEmailAsync(
            user.Email!,
            "Welcome to QYNTRA AI — Verify Your Email",
            BuildBrandedOtpEmail(
                user.FullName,
                otp,
                heading: "Welcome to QYNTRA AI",
                introText: "We're thrilled to have you on board! Enter the 6-digit verification code below to confirm your email address and activate your free QYNTRA AI account.",
                isWelcome: true));

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Action = "RegisterOtpSent",
            EntityName = "Users",
            EntityId = user.Id.ToString(),
            Details = $"OTP sent to {user.Email}",
            IpAddress = ipAddress
        });
        await _db.SaveChangesAsync();

        return new AuthResponse(
            string.Empty,
            string.Empty,
            DateTime.UtcNow,
            MapUserDto(user, allowedRole, profile),
            RequiresOtp: true,
            OtpMessage: _email.IsConfigured
                ? $"A 6-digit verification code has been sent to {user.Email}. Please check your Gmail inbox (and Spam folder)."
                : "SMTP not configured locally—use the dev verification code shown below.",
            DevOtpPreview: _email.IsConfigured ? null : otp
        );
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
                BuildBrandedOtpEmail(
                    user.FullName,
                    otp,
                    heading: "Admin Security Verification",
                    introText: "Use this 6-digit security code to complete your Admin sign-in to QYNTRA AI. If you did not attempt to sign in, change your password immediately.",
                    isWelcome: false));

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

        if (!user.EmailConfirmed)
        {
            var otp = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider);
            await _email.SendEmailAsync(
                user.Email!,
                "QYNTRA AI — Verify Your Email Address",
                $"<div style='font-family:Segoe UI,Arial,sans-serif;max-width:520px;margin:0 auto;padding:24px;border:1px solid #e2e8f0;border-radius:16px'>" +
                $"<h2 style='color:#0f172a;margin:0 0 8px'>Verify Your Email</h2>" +
                $"<p style='color:#475569;font-size:14px'>Hello <strong>{user.FullName}</strong>,</p>" +
                $"<p style='color:#475569;font-size:14px'>Please enter this 6-digit code to verify your email and sign in:</p>" +
                $"<div style='margin:20px 0;padding:16px;text-align:center;background:#f1f5f9;border-radius:12px;font-size:28px;font-weight:700;letter-spacing:8px;color:#7c3aed'>{otp}</div></div>");

            return new AuthResponse(
                string.Empty,
                string.Empty,
                DateTime.UtcNow,
                MapUserDto(user, role, user.Profile),
                RequiresOtp: true,
                OtpMessage: _email.IsConfigured
                    ? $"Your email is not verified yet. We sent a fresh 6-digit code to {user.Email}."
                    : "SMTP not configured locally—use the dev verification code shown below.",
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

    public async Task<AuthResponse> VerifyRegisterOtpAsync(VerifyAdminOtpRequest request, string? ipAddress, string? userAgent)
    {
        var user = await _userManager.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Email == request.Email.Trim().ToLowerInvariant());

        if (user == null || !user.IsActive)
            throw new UnauthorizedAccessException("Account not found or deactivated.");

        var validOtp = await _userManager.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider, request.Code.Trim());
        if (!validOtp)
            throw new UnauthorizedAccessException("Invalid or expired 6-digit verification code.");

        user.EmailConfirmed = true;
        await _userManager.UpdateAsync(user);

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Action = "EmailVerified",
            EntityName = "Users",
            EntityId = user.Id.ToString(),
            IpAddress = ipAddress
        });
        await _db.SaveChangesAsync();

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? "Student";
        return await IssueTokensAsync(user, role, user.Profile, ipAddress, userAgent);
    }

    public async Task<AuthResponse> ResendVerificationOtpAsync(ResendOtpRequest request)
    {
        var user = await _userManager.Users
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Email == request.Email.Trim().ToLowerInvariant());

        if (user == null || !user.IsActive)
            throw new InvalidOperationException("No active account found with this email.");

        var otp = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider);
        await _email.SendEmailAsync(
            user.Email!,
            "QYNTRA AI — Your Fresh Verification Code",
            BuildBrandedOtpEmail(
                user.FullName,
                otp,
                heading: "New Verification Code",
                introText: "Here is your fresh 6-digit verification code to confirm your email address and continue to QYNTRA AI.",
                isWelcome: false));

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? "Student";
        return new AuthResponse(
            string.Empty,
            string.Empty,
            DateTime.UtcNow,
            MapUserDto(user, role, user.Profile),
            RequiresOtp: true,
            OtpMessage: _email.IsConfigured
                ? $"A fresh 6-digit code was sent to {user.Email}. Check your Gmail inbox (or Spam folder)."
                : "SMTP not configured locally—use the dev verification code shown below.",
            DevOtpPreview: _email.IsConfigured ? null : otp
        );
    }

    private static string BuildBrandedOtpEmail(string fullName, string otp, string heading, string introText, bool isWelcome)
    {
        var safeName = System.Net.WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(fullName) ? "Learner" : fullName.Trim());
        var safeOtp = System.Net.WebUtility.HtmlEncode(otp);
        var welcomeSection = isWelcome
            ? @"
              <div style='margin:24px 0 0;padding:18px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:12px;'>
                <p style='margin:0 0 10px;font-size:12px;font-weight:700;text-transform:uppercase;letter-spacing:0.8px;color:#7c3aed;'>What awaits you inside QYNTRA AI</p>
                <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='font-size:13px;color:#334155;line-height:1.55;'>
                  <tr><td style='padding:3px 0;'>&#10003;&nbsp; <strong>Personal AI Tutor</strong> — Ask anything in Hindi, English or Hinglish</td></tr>
                  <tr><td style='padding:3px 0;'>&#10003;&nbsp; <strong>AI Video Mock Interviews</strong> — Practice with Arjun Kapoor &amp; get instant feedback</td></tr>
                  <tr><td style='padding:3px 0;'>&#10003;&nbsp; <strong>English Communication Coach</strong> — Hands-free speaking practice</td></tr>
                  <tr><td style='padding:3px 0;'>&#10003;&nbsp; <strong>Courses &amp; QR Certificates</strong> — Learn step by step &amp; get certified</td></tr>
                  <tr><td style='padding:3px 0;'>&#10003;&nbsp; <strong>QYNTRA Connect</strong> — Real-time chat &amp; study groups with learners</td></tr>
                </table>
              </div>"
            : string.Empty;

        return $@"<!DOCTYPE html>
<html lang='en'>
<head><meta charset='UTF-8'><meta name='viewport' content='width=device-width,initial-scale=1.0'></head>
<body style='margin:0;padding:0;background-color:#0b1020;font-family:Segoe UI,Helvetica,Arial,sans-serif;'>
  <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='background-color:#0b1020;padding:32px 16px;'>
    <tr>
      <td align='center'>
        <table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='max-width:560px;background-color:#ffffff;border-radius:18px;overflow:hidden;box-shadow:0 18px 45px rgba(0,0,0,0.35);'>
          <tr>
            <td style='background:linear-gradient(135deg,#7c3aed 0%,#06b6d4 100%);padding:28px 32px;text-align:center;'>
              <div style='display:inline-block;padding:6px 14px;border-radius:999px;background:rgba(255,255,255,0.18);color:#ffffff;font-size:11px;font-weight:700;letter-spacing:1.4px;text-transform:uppercase;margin-bottom:10px;'>LEARN &bull; ASSESS &bull; GROW</div>
              <h1 style='margin:0;color:#ffffff;font-size:26px;font-weight:800;letter-spacing:0.6px;'>QYNTRA <span style='opacity:0.9;'>AI</span></h1>
            </td>
          </tr>
          <tr>
            <td style='padding:32px 32px 24px;'>
              <h2 style='margin:0 0 10px;color:#0f172a;font-size:22px;font-weight:700;'>{heading}</h2>
              <p style='margin:0 0 14px;color:#334155;font-size:15px;line-height:1.6;'>Hello <strong>{safeName}</strong>,</p>
              <p style='margin:0 0 22px;color:#475569;font-size:14px;line-height:1.65;'>{introText}</p>

              <div style='margin:0 auto 18px;padding:20px 16px;text-align:center;background:linear-gradient(135deg,#f5f3ff 0%,#ecfeff 100%);border:2px dashed #7c3aed;border-radius:14px;'>
                <div style='font-size:11px;font-weight:700;letter-spacing:1.2px;text-transform:uppercase;color:#64748b;margin-bottom:8px;'>Your 6-Digit Verification Code</div>
                <div style='font-size:34px;font-weight:800;letter-spacing:10px;color:#6d28d9;font-family:Consolas,Courier New,monospace;'>{safeOtp}</div>
              </div>

              <p style='margin:0;color:#64748b;font-size:12px;text-align:center;'>&#9201; This code expires shortly. For your security, never share this OTP with anyone.</p>

              {welcomeSection}

              <div style='text-align:center;margin:26px 0 6px;'>
                <a href='https://qyntra-ai-cyan.vercel.app' style='display:inline-block;padding:12px 28px;border-radius:10px;background:linear-gradient(135deg,#7c3aed 0%,#06b6d4 100%);color:#ffffff;text-decoration:none;font-size:14px;font-weight:700;'>Open QYNTRA AI &rarr;</a>
              </div>
            </td>
          </tr>
          <tr>
            <td style='background-color:#f8fafc;border-top:1px solid #e2e8f0;padding:18px 28px;text-align:center;'>
              <p style='margin:0 0 4px;color:#64748b;font-size:11px;'>If you did not request this email, you can safely ignore it.</p>
              <p style='margin:0;color:#94a3b8;font-size:11px;'>&copy; 2026 QYNTRA AI &bull; 1/11, Surya Vihar, Dundahera Village, Sector 21, Gurugram, Haryana 122016</p>
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>";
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
