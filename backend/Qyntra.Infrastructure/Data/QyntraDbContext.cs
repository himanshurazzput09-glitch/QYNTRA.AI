using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Qyntra.Domain.Common;
using Qyntra.Domain.Entities;

namespace Qyntra.Infrastructure.Data;

public class QyntraDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public QyntraDbContext(DbContextOptions<QyntraDbContext> options) : base(options) { }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<SkillCategory> SkillCategories => Set<SkillCategory>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<Assessment> Assessments => Set<Assessment>();
    public DbSet<AssessmentQuestion> AssessmentQuestions => Set<AssessmentQuestion>();
    public DbSet<QuestionOption> QuestionOptions => Set<QuestionOption>();
    public DbSet<AssessmentAttempt> AssessmentAttempts => Set<AssessmentAttempt>();
    public DbSet<UserAnswer> UserAnswers => Set<UserAnswer>();
    public DbSet<CodingProblem> CodingProblems => Set<CodingProblem>();
    public DbSet<CodingSubmission> CodingSubmissions => Set<CodingSubmission>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseModule> CourseModules => Set<CourseModule>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<CourseEnrollment> CourseEnrollments => Set<CourseEnrollment>();
    public DbSet<LearningProgress> LearningProgress => Set<LearningProgress>();
    public DbSet<LearningRoadmap> LearningRoadmaps => Set<LearningRoadmap>();
    public DbSet<RoadmapItem> RoadmapItems => Set<RoadmapItem>();
    public DbSet<InterviewCategory> InterviewCategories => Set<InterviewCategory>();
    public DbSet<InterviewRole> InterviewRoles => Set<InterviewRole>();
    public DbSet<InterviewSession> InterviewSessions => Set<InterviewSession>();
    public DbSet<InterviewQuestion> InterviewQuestions => Set<InterviewQuestion>();
    public DbSet<InterviewAnswer> InterviewAnswers => Set<InterviewAnswer>();
    public DbSet<AIReport> AIReports => Set<AIReport>();
    public DbSet<Certificate> Certificates => Set<Certificate>();
    public DbSet<InternshipEnrollment> InternshipEnrollments => Set<InternshipEnrollment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<UserSubscription> UserSubscriptions => Set<UserSubscription>();
    public DbSet<PaymentOrder> PaymentOrders => Set<PaymentOrder>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<PaymentWebhook> PaymentWebhooks => Set<PaymentWebhook>();
    public DbSet<PaymentInvoice> PaymentInvoices => Set<PaymentInvoice>();
    public DbSet<RefundRequest> RefundRequests => Set<RefundRequest>();
    public DbSet<TutorConversation> TutorConversations => Set<TutorConversation>();
    public DbSet<TutorMessage> TutorMessages => Set<TutorMessage>();
    public DbSet<TutorLearningProgress> TutorLearningProgress => Set<TutorLearningProgress>();
    public DbSet<CommunicationSession> CommunicationSessions => Set<CommunicationSession>();
    public DbSet<CommunicationTurn> CommunicationTurns => Set<CommunicationTurn>();
    public DbSet<ConnectUserSetting> ConnectUserSettings => Set<ConnectUserSetting>();
    public DbSet<ConnectConversation> ConnectConversations => Set<ConnectConversation>();
    public DbSet<ConnectParticipant> ConnectParticipants => Set<ConnectParticipant>();
    public DbSet<ConnectMessage> ConnectMessages => Set<ConnectMessage>();
    public DbSet<ConnectBlockedUser> ConnectBlockedUsers => Set<ConnectBlockedUser>();
    public DbSet<ConnectReport> ConnectReports => Set<ConnectReport>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Explicit table names matching the normalized schema
        builder.Entity<ApplicationUser>(e =>
        {
            e.ToTable("Users");
            e.HasQueryFilter(u => !u.IsDeleted);
            e.HasIndex(u => u.Email).IsUnique();
        });
        builder.Entity<ApplicationRole>(e => e.ToTable("Roles"));
        builder.Entity<IdentityUserRole<Guid>>(e => e.ToTable("UserRoles"));
        builder.Entity<IdentityUserClaim<Guid>>(e => e.ToTable("UserClaims"));
        builder.Entity<IdentityUserLogin<Guid>>(e => e.ToTable("UserLogins"));
        builder.Entity<IdentityRoleClaim<Guid>>(e => e.ToTable("RoleClaims"));
        builder.Entity<IdentityUserToken<Guid>>(e => e.ToTable("UserTokens"));

        builder.Entity<UserProfile>(e =>
        {
            e.ToTable("UserProfiles");
            e.HasOne(p => p.User).WithOne(u => u.Profile).HasForeignKey<UserProfile>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(p => p.UserId).IsUnique();
        });

        builder.Entity<TutorConversation>(e =>
        {
            e.ToTable("TutorConversations");
            e.HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(c => new { c.UserId, c.UpdatedAt });
            e.HasQueryFilter(c => !c.IsDeleted);
        });

        builder.Entity<TutorMessage>(e =>
        {
            e.ToTable("TutorMessages");
            e.HasOne(m => m.Conversation).WithMany(c => c.Messages).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(m => new { m.ConversationId, m.CreatedAt });
            e.HasQueryFilter(m => !m.IsDeleted);
        });

        builder.Entity<TutorLearningProgress>(e =>
        {
            e.ToTable("TutorLearningProgress");
            e.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(p => new { p.UserId, p.Topic }).IsUnique();
            e.HasQueryFilter(p => !p.IsDeleted);
        });

        builder.Entity<CommunicationSession>(e =>
        {
            e.ToTable("CommunicationSessions");
            e.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(s => new { s.UserId, s.CreatedAt });
            e.HasQueryFilter(s => !s.IsDeleted);
        });

        builder.Entity<CommunicationTurn>(e =>
        {
            e.ToTable("CommunicationTurns");
            e.HasOne(t => t.Session).WithMany(s => s.Turns).HasForeignKey(t => t.SessionId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(t => new { t.SessionId, t.CreatedAt });
            e.HasQueryFilter(t => !t.IsDeleted);
        });

        builder.Entity<ConnectUserSetting>(e =>
        {
            e.ToTable("ConnectUserSettings");
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        builder.Entity<ConnectConversation>(e =>
        {
            e.ToTable("ConnectConversations");
            e.HasIndex(x => x.LastMessageAt);
            e.HasQueryFilter(x => !x.IsDeleted);
        });

        builder.Entity<ConnectParticipant>(e =>
        {
            e.ToTable("ConnectParticipants");
            e.HasOne(p => p.Conversation).WithMany(c => c.Participants).HasForeignKey(p => p.ConversationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(p => new { p.ConversationId, p.UserId }).IsUnique();
            e.HasQueryFilter(p => !p.IsDeleted);
        });

        builder.Entity<ConnectMessage>(e =>
        {
            e.ToTable("ConnectMessages");
            e.HasOne(m => m.Conversation).WithMany(c => c.Messages).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.Sender).WithMany().HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(m => new { m.ConversationId, m.CreatedAt });
            e.HasQueryFilter(m => !m.IsDeleted);
        });

        builder.Entity<ConnectBlockedUser>(e =>
        {
            e.ToTable("ConnectBlockedUsers");
            e.HasIndex(b => new { b.BlockerUserId, b.BlockedUserId }).IsUnique();
            e.HasQueryFilter(b => !b.IsDeleted);
        });

        builder.Entity<ConnectReport>(e =>
        {
            e.ToTable("ConnectReports");
            e.HasQueryFilter(r => !r.IsDeleted);
        });

        builder.Entity<RefreshToken>(e =>
        {
            e.ToTable("RefreshTokens");
            e.HasOne(rt => rt.User).WithMany(u => u.RefreshTokens).HasForeignKey(rt => rt.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(rt => rt.Token).IsUnique();
        });

        builder.Entity<SkillCategory>(e =>
        {
            e.ToTable("SkillCategories");
            e.HasIndex(c => c.Slug).IsUnique();
            e.HasQueryFilter(c => !c.IsDeleted);
        });

        builder.Entity<Skill>(e =>
        {
            e.ToTable("Skills");
            e.HasIndex(s => s.Slug).IsUnique();
            e.HasOne(s => s.SkillCategory).WithMany(c => c.Skills).HasForeignKey(s => s.SkillCategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(s => !s.IsDeleted);
        });

        builder.Entity<Assessment>(e =>
        {
            e.ToTable("Assessments");
            e.HasOne(a => a.Skill).WithMany(s => s.Assessments).HasForeignKey(a => a.SkillId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(a => !a.IsDeleted);
        });

        builder.Entity<AssessmentQuestion>(e =>
        {
            e.ToTable("AssessmentQuestions");
            e.HasOne(q => q.Assessment).WithMany(a => a.Questions).HasForeignKey(q => q.AssessmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(q => !q.IsDeleted);
        });

        builder.Entity<QuestionOption>(e =>
        {
            e.ToTable("QuestionOptions");
            e.HasOne(o => o.Question).WithMany(q => q.Options).HasForeignKey(o => o.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssessmentAttempt>(e =>
        {
            e.ToTable("AssessmentAttempts");
            e.HasOne(a => a.User).WithMany(u => u.AssessmentAttempts).HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Assessment).WithMany(a => a.Attempts).HasForeignKey(a => a.AssessmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(a => new { a.UserId, a.StartedAt });
        });

        builder.Entity<UserAnswer>(e =>
        {
            e.ToTable("UserAnswers");
            e.HasOne(ua => ua.Attempt).WithMany(a => a.UserAnswers).HasForeignKey(ua => ua.AttemptId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(ua => ua.Question).WithMany(q => q.UserAnswers).HasForeignKey(ua => ua.QuestionId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(ua => new { ua.AttemptId, ua.QuestionId }).IsUnique();
        });

        builder.Entity<CodingProblem>(e =>
        {
            e.ToTable("CodingProblems");
            e.HasIndex(p => p.Slug).IsUnique();
            e.HasOne(p => p.Skill).WithMany(s => s.CodingProblems).HasForeignKey(p => p.SkillId).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(p => !p.IsDeleted);
        });

        builder.Entity<CodingSubmission>(e =>
        {
            e.ToTable("CodingSubmissions");
            e.HasOne(s => s.User).WithMany(u => u.CodingSubmissions).HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(s => s.Problem).WithMany(p => p.Submissions).HasForeignKey(s => s.ProblemId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(s => new { s.UserId, s.ProblemId, s.CreatedAt });
        });

        builder.Entity<Course>(e =>
        {
            e.ToTable("Courses");
            e.HasIndex(c => c.Slug).IsUnique();
            e.HasOne(c => c.SkillCategory).WithMany(sc => sc.Courses).HasForeignKey(c => c.SkillCategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.Instructor).WithMany().HasForeignKey(c => c.InstructorId).OnDelete(DeleteBehavior.SetNull);
            e.HasQueryFilter(c => !c.IsDeleted);
        });

        builder.Entity<CourseModule>(e =>
        {
            e.ToTable("CourseModules");
            e.HasOne(m => m.Course).WithMany(c => c.Modules).HasForeignKey(m => m.CourseId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(m => !m.IsDeleted);
        });

        builder.Entity<Lesson>(e =>
        {
            e.ToTable("Lessons");
            e.HasOne(l => l.Module).WithMany(m => m.Lessons).HasForeignKey(l => l.ModuleId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(l => !l.IsDeleted);
        });

        builder.Entity<CourseEnrollment>(e =>
        {
            e.ToTable("CourseEnrollments");
            e.HasOne(ce => ce.User).WithMany(u => u.CourseEnrollments).HasForeignKey(ce => ce.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(ce => ce.Course).WithMany(c => c.Enrollments).HasForeignKey(ce => ce.CourseId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(ce => new { ce.UserId, ce.CourseId }).IsUnique();
        });

        builder.Entity<LearningProgress>(e =>
        {
            e.ToTable("LearningProgress");
            e.HasOne(lp => lp.User).WithMany().HasForeignKey(lp => lp.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(lp => lp.Lesson).WithMany().HasForeignKey(lp => lp.LessonId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(lp => lp.Enrollment).WithMany(ce => ce.LessonProgress).HasForeignKey(lp => lp.EnrollmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(lp => new { lp.EnrollmentId, lp.LessonId }).IsUnique();
        });

        builder.Entity<LearningRoadmap>(e =>
        {
            e.ToTable("LearningRoadmaps");
            e.HasOne(r => r.User).WithMany(u => u.LearningRoadmaps).HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(r => !r.IsDeleted);
        });

        builder.Entity<RoadmapItem>(e =>
        {
            e.ToTable("RoadmapItems");
            e.HasOne(ri => ri.Roadmap).WithMany(r => r.Items).HasForeignKey(ri => ri.RoadmapId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InterviewCategory>(e =>
        {
            e.ToTable("InterviewCategories");
            e.HasIndex(c => c.Slug).IsUnique();
            e.HasQueryFilter(c => !c.IsDeleted);
        });

        builder.Entity<InterviewRole>(e =>
        {
            e.ToTable("InterviewRoles");
            e.HasIndex(r => r.Slug).IsUnique();
            e.HasOne(r => r.Category).WithMany(c => c.Roles).HasForeignKey(r => r.CategoryId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(r => !r.IsDeleted);
        });

        builder.Entity<InterviewSession>(e =>
        {
            e.ToTable("InterviewSessions");
            e.HasOne(i => i.User).WithMany(u => u.InterviewSessions).HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InterviewQuestion>(e =>
        {
            e.ToTable("InterviewQuestions");
            e.HasOne(q => q.Session).WithMany(s => s.Questions).HasForeignKey(q => q.SessionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InterviewAnswer>(e =>
        {
            e.ToTable("InterviewAnswers");
            e.HasOne(a => a.Question).WithOne(q => q.Answer).HasForeignKey<InterviewAnswer>(a => a.QuestionId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(a => a.QuestionId).IsUnique();
        });

        builder.Entity<AIReport>(e =>
        {
            e.ToTable("AIReports");
            e.HasOne(r => r.User).WithMany(u => u.AIReports).HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Certificate>(e =>
        {
            e.ToTable("Certificates");
            e.HasIndex(c => c.CertificateNumber).IsUnique();
            e.HasIndex(c => c.VerificationCode).IsUnique();
            e.HasOne(c => c.User).WithMany(u => u.Certificates).HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Course).WithMany().HasForeignKey(c => c.CourseId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.AssessmentAttempt).WithMany().HasForeignKey(c => c.AssessmentAttemptId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Notification>(e =>
        {
            e.ToTable("Notifications");
            e.HasOne(n => n.User).WithMany(u => u.Notifications).HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });
        });

        builder.Entity<AuditLog>(e =>
        {
            e.ToTable("AuditLogs");
            e.HasIndex(a => a.CreatedAt);
        });

        builder.Entity<SubscriptionPlan>(e =>
        {
            e.ToTable("SubscriptionPlans");
            e.HasIndex(p => p.Code).IsUnique();
            e.HasQueryFilter(p => !p.IsDeleted);
        });

        builder.Entity<UserSubscription>(e =>
        {
            e.ToTable("UserSubscriptions");
            e.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(s => s.Plan).WithMany(p => p.Subscriptions).HasForeignKey(s => s.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(s => new { s.UserId, s.Status });
        });

        builder.Entity<PaymentOrder>(e =>
        {
            e.ToTable("PaymentOrders");
            e.HasOne(o => o.User).WithMany().HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(o => o.Plan).WithMany().HasForeignKey(o => o.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(o => o.RazorpayOrderId).IsUnique();
            e.HasIndex(o => o.IdempotencyKey).IsUnique();
        });

        builder.Entity<PaymentTransaction>(e =>
        {
            e.ToTable("PaymentTransactions");
            e.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(t => t.Plan).WithMany().HasForeignKey(t => t.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(t => t.Order).WithMany().HasForeignKey(t => t.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(t => t.RazorpayPaymentId).IsUnique();
        });

        builder.Entity<PaymentWebhook>(e =>
        {
            e.ToTable("PaymentWebhooks");
            e.HasIndex(w => w.EventId).IsUnique();
        });

        builder.Entity<PaymentInvoice>(e =>
        {
            e.ToTable("PaymentInvoices");
            e.HasOne(i => i.User).WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(i => i.Transaction).WithMany().HasForeignKey(i => i.TransactionId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(i => i.InvoiceNumber).IsUnique();
        });

        builder.Entity<RefundRequest>(e =>
        {
            e.ToTable("RefundRequests");
            e.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Transaction).WithMany().HasForeignKey(r => r.TransactionId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
