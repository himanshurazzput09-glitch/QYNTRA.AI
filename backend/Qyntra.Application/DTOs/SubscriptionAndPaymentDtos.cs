using System.ComponentModel.DataAnnotations;

namespace Qyntra.Application.DTOs;

public record SubscriptionPlanDto(
    Guid Id,
    string Code,
    string Name,
    string Description,
    long PriceInPaise,
    decimal PriceInRupees,
    string Currency,
    int DurationDays,
    List<string> Features,
    int AssessmentLimit,
    int InterviewLimit,
    bool IsPopular,
    bool IsActive
);

public record UserSubscriptionDto(
    Guid Id,
    string PlanCode,
    string PlanName,
    long PriceInPaise,
    string Status,
    DateTime SubscriptionStartDate,
    DateTime SubscriptionEndDate,
    bool AutoRenew,
    DateTime? CancelledAt
);

public record CreateOrderRequest(
    [Required] Guid PlanId,
    string? IdempotencyKey = null
);

public record CreateOrderResponse(
    Guid OrderId,
    string RazorpayOrderId,
    string RazorpayKeyId,
    long AmountInPaise,
    string Currency,
    string PlanName,
    string CustomerName,
    string CustomerEmail,
    bool TestMode
);

public record VerifyPaymentRequest(
    [Required] string RazorpayOrderId,
    [Required] string RazorpayPaymentId,
    [Required] string RazorpaySignature,
    string? Method = null
);

public record PaymentTransactionDto(
    Guid Id,
    Guid OrderId,
    string PlanName,
    string RazorpayOrderId,
    string RazorpayPaymentId,
    long AmountInPaise,
    decimal AmountInRupees,
    string Currency,
    string PaymentStatus,
    string? Method,
    string? FailureReason,
    DateTime CreatedAt,
    Guid? InvoiceId,
    string? InvoiceNumber
);

public record RefundRequestDto(
    Guid Id,
    Guid TransactionId,
    string UserName,
    string UserEmail,
    string PlanName,
    string Reason,
    string Status,
    long AmountInPaise,
    string? AdminNotes,
    DateTime CreatedAt
);

public record CreateRefundRequest(
    [Required] Guid TransactionId,
    [Required, MinLength(5)] string Reason
);

public record UpdatePlanRequest(
    [Required] string Name,
    [Required] string Description,
    [Range(0, 10000000)] long PriceInPaise,
    [Range(1, 3650)] int DurationDays,
    List<string> Features,
    int AssessmentLimit,
    int InterviewLimit,
    bool IsActive
);

public record AdminRevenueDto(
    decimal TotalRevenueRupees,
    decimal MonthlyRevenueRupees,
    int TotalSuccessfulPayments,
    int FailedPayments,
    int ActiveSubscriptions,
    int FreeUsers,
    int ProUsers,
    int PremiumUsers,
    List<PaymentTransactionDto> RecentTransactions,
    List<RefundRequestDto> RefundRequests
);
