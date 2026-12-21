using Qyntra.Application.DTOs;
using Qyntra.Domain.Enums;

namespace Qyntra.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, string? ipAddress, string? userAgent);
    Task<AuthResponse> LoginAsync(LoginRequest request, string? ipAddress, string? userAgent);
    Task<AuthResponse> VerifyAdminOtpAsync(VerifyAdminOtpRequest request, string? ipAddress, string? userAgent);
    Task<AuthResponse> VerifyRegisterOtpAsync(VerifyAdminOtpRequest request, string? ipAddress, string? userAgent);
    Task<AuthResponse> ResendVerificationOtpAsync(ResendOtpRequest request);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken, string? ipAddress, string? userAgent);
    Task LogoutAsync(Guid userId, string? refreshToken);
    Task<string> ForgotPasswordAsync(ForgotPasswordRequest request);
    Task ResetPasswordAsync(ResetPasswordRequest request);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request);
    Task VerifyEmailAsync(VerifyEmailRequest request);
    Task<UserDto> GetProfileAsync(Guid userId);
    Task<UserDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request);
}

public interface IGeminiAIService
{
    Task<List<(string QuestionText, QuestionType Type, string Topic, string Explanation, List<(string Text, bool IsCorrect)> Options, string? CorrectShortAnswer)>> GenerateAssessmentQuestionsAsync(string skillName, DifficultyLevel difficulty, int count);
    Task<AIWeaknessAnalysisDto> AnalyzeAssessmentPerformanceAsync(string skillName, double percentageScore, List<TopicPerformanceDto> topicBreakdown);
    Task<(bool IsCorrect, string Feedback)> EvaluateShortAnswerAsync(string questionText, string expectedAnswer, string userAnswer);
    Task<(string Summary, int EstimatedWeeks, List<(string Title, List<string> Topics, List<string> Subtopics, double Hours, DifficultyLevel Difficulty, List<string> PracticeQuestions, List<string> Resources)> Items)> GenerateRoadmapAsync(string careerGoal, DifficultyLevel currentLevel, int dailyMinutes, string preference, List<string> weakTopics);
    Task<List<(string QuestionText, string ExpectedKeyPoints, string TopicTag)>> GenerateInterviewQuestionsAsync(
        string category, string jobRole, string difficulty, string interviewType, string experienceLevel,
        int count, string? specificSkills = null, string? jobDescription = null, string? companyType = null, string? resumeText = null);
    Task<InterviewAnswerDto> EvaluateInterviewAnswerAsync(string category, string jobRole, string difficulty, string questionText, string expectedKeyPoints, string userAnswer);
    Task<AIReportDto> GeneratePerformanceReportAsync(Guid userId, string fullName, double avgScore, List<SkillProgressPointDto> skills, List<TopicPerformanceDto> topics);
    Task<GeneratedCodingProblemPayload> GenerateCodingProblemAsync(string topic, string difficulty, IEnumerable<string> existingTitles);
}

public interface ISandboxedCodeRunner
{
    Task<CodingSubmissionResultDto> ExecuteAsync(string language, string sourceCode, List<(string Input, string Expected)> testCases, int timeLimitMs);
}

public interface ICertificatePdfService
{
    byte[] GenerateCertificatePdf(CertificateDto certificate);
    byte[] GenerateVerificationQrPng(string verificationCode);
    byte[] GenerateInterviewReportPdf(InterviewSessionDto session, string candidateName);
    byte[] GenerateInvoicePdf(string invoiceNumber, string customerName, string customerEmail, string planName, decimal amountRupees, string currency, DateTime issuedAt, string paymentId);
}

public interface IRazorpayService
{
    bool IsConfigured { get; }
    string KeyId { get; }
    bool IsTestMode { get; }
    Task<string> CreateOrderAsync(long amountInPaise, string currency, string receipt);
    bool VerifyPaymentSignature(string razorpayOrderId, string razorpayPaymentId, string razorpaySignature);
    bool VerifyWebhookSignature(string rawPayload, string razorpaySignature);
}

public interface IEmailService
{
    bool IsConfigured { get; }
    Task SendEmailAsync(string toEmail, string subject, string htmlBody);
}
