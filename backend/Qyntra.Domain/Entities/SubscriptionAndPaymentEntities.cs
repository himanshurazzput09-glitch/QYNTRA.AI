using Qyntra.Domain.Common;

namespace Qyntra.Domain.Entities;

public class SubscriptionPlan : BaseEntity
{
    public string Code { get; set; } = string.Empty; // FREE, PRO, PREMIUM
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public long PriceInPaise { get; set; } // e.g. 29900 = ₹299.00
    public string Currency { get; set; } = "INR";
    public int DurationDays { get; set; } = 30;
    public string FeaturesJson { get; set; } = "[]";
    public int AssessmentLimit { get; set; } = -1; // -1 = unlimited
    public int InterviewLimit { get; set; } = -1;
    public bool IsPopular { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }

    public ICollection<UserSubscription> Subscriptions { get; set; } = new List<UserSubscription>();
}

public class UserSubscription : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid PlanId { get; set; }
    public SubscriptionPlan Plan { get; set; } = null!;

    public string Status { get; set; } = "Active"; // Active, Cancelled, Expired, Pending
    public DateTime SubscriptionStartDate { get; set; } = DateTime.UtcNow;
    public DateTime SubscriptionEndDate { get; set; } = DateTime.UtcNow.AddDays(30);
    public bool AutoRenew { get; set; } = true;
    public DateTime? CancelledAt { get; set; }
}

public class PaymentOrder : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid PlanId { get; set; }
    public SubscriptionPlan Plan { get; set; } = null!;

    public string RazorpayOrderId { get; set; } = string.Empty;
    public string Receipt { get; set; } = string.Empty;
    public long AmountInPaise { get; set; }
    public string Currency { get; set; } = "INR";
    public string PaymentStatus { get; set; } = "Created"; // Created, Paid, Failed
    public string IdempotencyKey { get; set; } = string.Empty;
}

public class PaymentTransaction : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid PlanId { get; set; }
    public SubscriptionPlan Plan { get; set; } = null!;

    public Guid OrderId { get; set; }
    public PaymentOrder Order { get; set; } = null!;

    public string RazorpayOrderId { get; set; } = string.Empty;
    public string RazorpayPaymentId { get; set; } = string.Empty;
    public string RazorpaySignature { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public string PaymentStatus { get; set; } = "Success"; // Success, Failed, Refunded
    public string? Method { get; set; }
    public string? FailureReason { get; set; }
}

public class PaymentWebhook : BaseEntity
{
    public string EventId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public bool IsProcessed { get; set; }
    public DateTime? ProcessedAt { get; set; }
}

public class PaymentInvoice : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid TransactionId { get; set; }
    public PaymentTransaction Transaction { get; set; } = null!;

    public string InvoiceNumber { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
}

public class RefundRequest : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid TransactionId { get; set; }
    public PaymentTransaction Transaction { get; set; } = null!;

    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
    public long Amount { get; set; }
    public string? RazorpayRefundId { get; set; }
    public string? AdminNotes { get; set; }
}
