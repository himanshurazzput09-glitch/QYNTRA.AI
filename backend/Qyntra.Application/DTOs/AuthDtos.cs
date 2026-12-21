using System.ComponentModel.DataAnnotations;

namespace Qyntra.Application.DTOs;

public record RegisterRequest(
    [Required, MinLength(2), MaxLength(100)] string FullName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(8), MaxLength(100)] string Password,
    string Role = "Student"
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record RefreshTokenRequest([Required] string RefreshToken);

public record ForgotPasswordRequest([Required, EmailAddress] string Email);

public record ResetPasswordRequest(
    [Required, EmailAddress] string Email,
    [Required] string Token,
    [Required, MinLength(8)] string NewPassword
);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, MinLength(8)] string NewPassword
);

public record VerifyEmailRequest(
    [Required, EmailAddress] string Email,
    [Required] string Token
);

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserDto User,
    bool RequiresOtp = false,
    string? OtpMessage = null,
    string? DevOtpPreview = null
);

public record VerifyAdminOtpRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(6), MaxLength(6)] string Code
);

public record ResendOtpRequest(
    [Required, EmailAddress] string Email
);

public record UserDto(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    bool EmailConfirmed,
    bool IsActive,
    UserProfileDto? Profile
);

public record UserProfileDto(
    string? Bio,
    string? AvatarUrl,
    string? Location,
    string? CurrentRole,
    string? TargetRole,
    string? ExperienceLevel,
    string? GithubUrl,
    string? LinkedInUrl,
    int DailyLearningMinutes,
    int LearningStreak,
    int TotalLearningMinutes
);

public record UpdateProfileRequest(
    [Required, MinLength(2), MaxLength(100)] string FullName,
    string? Bio,
    string? AvatarUrl,
    string? Location,
    string? CurrentRole,
    string? TargetRole,
    string? ExperienceLevel,
    string? GithubUrl,
    string? LinkedInUrl,
    [Range(10, 600)] int DailyLearningMinutes
);
