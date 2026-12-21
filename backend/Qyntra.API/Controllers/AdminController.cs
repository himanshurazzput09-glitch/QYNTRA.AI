using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Qyntra.Application.DTOs;
using Qyntra.Application.Interfaces;
using Qyntra.Domain.Entities;
using Qyntra.Infrastructure.Data;

namespace Qyntra.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly QyntraDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITutorService _tutorService;

    public AdminController(QyntraDbContext db, UserManager<ApplicationUser> userManager, ITutorService tutorService)
    {
        _db = db;
        _userManager = userManager;
        _tutorService = tutorService;
    }

    [HttpGet("tutor-analytics")]
    public async Task<ActionResult<AdminTutorAnalyticsDto>> GetTutorAnalytics()
        => Ok(await _tutorService.GetAdminAnalyticsAsync());

    [HttpGet("overview")]
    public async Task<ActionResult<AdminDashboardDto>> GetOverview()
    {
        var logs = await _db.AuditLogs.OrderByDescending(l => l.CreatedAt).Take(10).AsNoTracking().ToListAsync();
        return Ok(new AdminDashboardDto(
            await _db.Users.CountAsync(),
            await _db.Users.CountAsync(u => u.IsActive),
            await _db.Assessments.CountAsync(),
            await _db.AssessmentAttempts.CountAsync(),
            await _db.Courses.CountAsync(),
            await _db.AssessmentQuestions.CountAsync(),
            await _db.CodingProblems.CountAsync(),
            await _db.Certificates.CountAsync(),
            logs.Select(l => new RecentActivityDto(l.Action, l.EntityName, l.Details ?? l.EntityId ?? "", l.CreatedAt)).ToList()
        ));
    }

    [HttpGet("users")]
    public async Task<ActionResult<List<AdminUserDto>>> GetUsers()
    {
        var users = await _db.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
        var list = new List<AdminUserDto>();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            list.Add(new AdminUserDto(u.Id, u.FullName, u.Email ?? "", roles.FirstOrDefault() ?? "Student", u.IsActive, u.EmailConfirmed, u.CreatedAt));
        }
        return Ok(list);
    }

    [HttpPatch("users/{id:guid}/toggle-active")]
    public async Task<IActionResult> ToggleActive(Guid id)
    {
        var user = await _db.Users.FindAsync(id) ?? throw new KeyNotFoundException("User not found.");
        user.IsActive = !user.IsActive;
        _db.AuditLogs.Add(new AuditLog { Action = "ToggleUserActive", EntityName = "Users", EntityId = id.ToString(), Details = $"IsActive={user.IsActive}" });
        await _db.SaveChangesAsync();
        return Ok(new { id = user.Id, isActive = user.IsActive });
    }

    [HttpPatch("users/{id:guid}/role")]
    public async Task<IActionResult> UpdateRole(Guid id, [FromBody] UpdateRoleRequest request)
    {
        var user = await _userManager.FindByIdAsync(id.ToString()) ?? throw new KeyNotFoundException("User not found.");
        var current = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, current);
        await _userManager.AddToRoleAsync(user, request.Role);
        _db.AuditLogs.Add(new AuditLog { Action = "ChangeRole", EntityName = "Users", EntityId = id.ToString(), Details = $"Role={request.Role}" });
        await _db.SaveChangesAsync();
        return Ok(new { id = user.Id, role = request.Role });
    }

    [HttpPost("questions")]
    public async Task<IActionResult> CreateQuestion([FromBody] CreateQuestionRequest request)
    {
        var asmt = await _db.Assessments.Include(a => a.Questions).FirstOrDefaultAsync(a => a.Id == request.AssessmentId)
            ?? throw new KeyNotFoundException("Assessment not found.");

        var q = new AssessmentQuestion
        {
            AssessmentId = asmt.Id,
            QuestionText = request.QuestionText,
            QuestionType = request.QuestionType,
            Difficulty = request.Difficulty,
            Topic = request.Topic,
            Explanation = request.Explanation,
            CorrectShortAnswer = request.CorrectShortAnswer,
            OrderIndex = asmt.Questions.Count + 1,
            Points = 1
        };
        int oIdx = 1;
        foreach (var opt in request.Options)
        {
            q.Options.Add(new QuestionOption { OptionText = opt.OptionText, IsCorrect = opt.IsCorrect, OrderIndex = oIdx++ });
        }
        _db.AssessmentQuestions.Add(q);
        await _db.SaveChangesAsync();
        return Ok(new { id = q.Id, q.QuestionText });
    }

    [HttpDelete("questions/{id:guid}")]
    public async Task<IActionResult> DeleteQuestion(Guid id)
    {
        var q = await _db.AssessmentQuestions.FindAsync(id) ?? throw new KeyNotFoundException("Question not found.");
        q.IsDeleted = true;
        q.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("certificates")]
    public async Task<ActionResult<List<CertificateDto>>> GetAllCertificates()
    {
        var certs = await _db.Certificates.OrderByDescending(c => c.IssuedAt).AsNoTracking().ToListAsync();
        return Ok(certs.Select(c => new CertificateDto(c.Id, c.CertificateNumber, c.StudentName, c.Title, c.IssuedAt, c.Score, c.VerificationCode, c.IsValid)).ToList());
    }

    [HttpPost("interview-categories")]
    public async Task<IActionResult> CreateInterviewCategory([FromBody] CreateInterviewCategoryRequest request)
    {
        var slug = request.Name.ToLowerInvariant().Replace(" ", "-") + "-" + Guid.NewGuid().ToString("N")[..4];
        var cat = new InterviewCategory
        {
            Name = request.Name,
            Slug = slug,
            Description = request.Description,
            DisplayOrder = await _db.InterviewCategories.CountAsync() + 1
        };
        _db.InterviewCategories.Add(cat);
        await _db.SaveChangesAsync();
        return Ok(new { id = cat.Id, cat.Name });
    }

    [HttpPost("interview-roles")]
    public async Task<IActionResult> CreateInterviewRole([FromBody] CreateInterviewRoleRequest request)
    {
        var cat = await _db.InterviewCategories.FindAsync(request.CategoryId) ?? throw new KeyNotFoundException("Category not found.");
        var slug = request.Name.ToLowerInvariant().Replace(" ", "-") + "-" + Guid.NewGuid().ToString("N")[..4];
        var role = new InterviewRole
        {
            CategoryId = cat.Id,
            Name = request.Name,
            Slug = slug,
            DefaultSkillsCsv = request.DefaultSkillsCsv,
            IsPopular = request.IsPopular
        };
        _db.InterviewRoles.Add(role);
        await _db.SaveChangesAsync();
        return Ok(new { id = role.Id, role.Name });
    }

    [HttpDelete("interview-roles/{id:guid}")]
    public async Task<IActionResult> DeleteInterviewRole(Guid id)
    {
        var role = await _db.InterviewRoles.FindAsync(id) ?? throw new KeyNotFoundException("Role not found.");
        role.IsDeleted = true;
        role.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("update-credentials")]
    public async Task<IActionResult> UpdateAdminCredentials([FromBody] UpdateAdminCredentialsRequest request)
    {
        var userId = User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier);
        var admin = await _userManager.FindByIdAsync(userId!) ?? throw new KeyNotFoundException("Admin user not found.");

        var passwordOk = await _userManager.CheckPasswordAsync(admin, request.CurrentPassword);
        if (!passwordOk)
            throw new UnauthorizedAccessException("Current password is incorrect.");

        if (!string.IsNullOrWhiteSpace(request.FullName))
            admin.FullName = request.FullName.Trim();

        if (!string.IsNullOrWhiteSpace(request.NewEmail) && !request.NewEmail.Equals(admin.Email, StringComparison.OrdinalIgnoreCase))
        {
            var normalized = request.NewEmail.Trim().ToLowerInvariant();
            var existing = await _userManager.FindByEmailAsync(normalized);
            if (existing != null && existing.Id != admin.Id)
                throw new InvalidOperationException("Another account already uses this email.");

            admin.Email = normalized;
            admin.UserName = normalized;
            admin.NormalizedEmail = normalized.ToUpperInvariant();
            admin.NormalizedUserName = normalized.ToUpperInvariant();
        }

        var updateRes = await _userManager.UpdateAsync(admin);
        if (!updateRes.Succeeded)
            throw new InvalidOperationException(string.Join("; ", updateRes.Errors.Select(e => e.Description)));

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            var passRes = await _userManager.ChangePasswordAsync(admin, request.CurrentPassword, request.NewPassword);
            if (!passRes.Succeeded)
                throw new InvalidOperationException(string.Join("; ", passRes.Errors.Select(e => e.Description)));
        }

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = admin.Id,
            Action = "UpdateAdminCredentials",
            EntityName = "Users",
            EntityId = admin.Id.ToString(),
            Details = $"Email={admin.Email}, Name={admin.FullName}"
        });
        await _db.SaveChangesAsync();

        return Ok(new { message = "Admin credentials updated successfully.", email = admin.Email, fullName = admin.FullName });
    }

    public record UpdateRoleRequest(string Role);
    public record CreateInterviewCategoryRequest(string Name, string Description);
    public record CreateInterviewRoleRequest(Guid CategoryId, string Name, string DefaultSkillsCsv, bool IsPopular);
    public record UpdateAdminCredentialsRequest(string CurrentPassword, string? FullName, string? NewEmail, string? NewPassword);
    public record UpdateRefundStatusRequest(string Status, string? AdminNotes);

    [HttpGet("revenue")]
    public async Task<ActionResult<AdminRevenueDto>> GetRevenueOverview()
    {
        var txs = await _db.PaymentTransactions
            .Include(t => t.Plan)
            .OrderByDescending(t => t.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        var successTxs = txs.Where(t => t.PaymentStatus == "Success").ToList();
        var failedCount = txs.Count(t => t.PaymentStatus == "Failed");
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var totalRevenue = successTxs.Sum(t => t.Amount) / 100m;
        var monthlyRevenue = successTxs.Where(t => t.CreatedAt >= monthStart).Sum(t => t.Amount) / 100m;

        var activeSubs = await _db.UserSubscriptions
            .Include(s => s.Plan)
            .Where(s => s.Status == "Active" && s.SubscriptionEndDate > now)
            .AsNoTracking()
            .ToListAsync();

        var totalUsers = await _db.Users.CountAsync();
        var proUsers = activeSubs.Count(s => s.Plan.Code == "PRO");
        var premiumUsers = activeSubs.Count(s => s.Plan.Code == "PREMIUM");
        var freeUsers = Math.Max(0, totalUsers - proUsers - premiumUsers);

        var refunds = await _db.RefundRequests
            .Include(r => r.User)
            .Include(r => r.Transaction).ThenInclude(t => t.Plan)
            .OrderByDescending(r => r.CreatedAt)
            .Take(20)
            .AsNoTracking()
            .ToListAsync();

        return Ok(new AdminRevenueDto(
            totalRevenue,
            monthlyRevenue,
            successTxs.Count,
            failedCount,
            activeSubs.Count,
            freeUsers,
            proUsers,
            premiumUsers,
            txs.Take(15).Select(t => new PaymentTransactionDto(
                t.Id, t.OrderId, t.Plan.Name, t.RazorpayOrderId, t.RazorpayPaymentId,
                t.Amount, t.Amount / 100m, t.Currency, t.PaymentStatus, t.Method, t.FailureReason,
                t.CreatedAt, null, null)).ToList(),
            refunds.Select(r => new RefundRequestDto(
                r.Id, r.TransactionId, r.User.FullName, r.User.Email ?? "", r.Transaction.Plan.Name,
                r.Reason, r.Status, r.Amount, r.AdminNotes, r.CreatedAt)).ToList()
        ));
    }

    [HttpPut("plans/{id:guid}")]
    public async Task<IActionResult> UpdatePlan(Guid id, [FromBody] UpdatePlanRequest request)
    {
        var plan = await _db.SubscriptionPlans.FindAsync(id) ?? throw new KeyNotFoundException("Plan not found.");
        plan.Name = request.Name;
        plan.Description = request.Description;
        plan.PriceInPaise = request.PriceInPaise;
        plan.DurationDays = request.DurationDays;
        plan.FeaturesJson = System.Text.Json.JsonSerializer.Serialize(request.Features);
        plan.AssessmentLimit = request.AssessmentLimit;
        plan.InterviewLimit = request.InterviewLimit;
        plan.IsActive = request.IsActive;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Plan updated successfully." });
    }

    [HttpPatch("refunds/{id:guid}")]
    public async Task<IActionResult> UpdateRefund(Guid id, [FromBody] UpdateRefundStatusRequest request)
    {
        var rr = await _db.RefundRequests.Include(r => r.Transaction).FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new KeyNotFoundException("Refund request not found.");

        rr.Status = request.Status;
        rr.AdminNotes = request.AdminNotes;
        if (request.Status == "Approved")
        {
            rr.Transaction.PaymentStatus = "Refunded";
        }
        await _db.SaveChangesAsync();
        return Ok(new { id = rr.Id, status = rr.Status });
    }

    [HttpPatch("certificates/{id:guid}/toggle-valid")]
    public async Task<IActionResult> ToggleCertificateValidity(Guid id)
    {
        var cert = await _db.Certificates.FindAsync(id)
            ?? throw new KeyNotFoundException("Certificate not found.");
        cert.IsValid = !cert.IsValid;
        cert.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { id = cert.Id, isValid = cert.IsValid });
    }

    [HttpGet("internships")]
    public async Task<IActionResult> GetAllInternships()
    {
        var list = await _db.InternshipEnrollments
            .Include(i => i.User)
            .OrderByDescending(i => i.CreatedAt)
            .Take(100)
            .AsNoTracking()
            .ToListAsync();

        return Ok(list.Select(i => new
        {
            id = i.Id,
            studentName = i.User.FullName,
            studentEmail = i.User.Email,
            track = i.Track,
            durationMonths = i.DurationMonths,
            durationDays = i.DurationDays,
            status = i.Status,
            projectTitle = i.ProjectTitle,
            projectUrl = i.ProjectUrl,
            projectSummary = i.ProjectSummary,
            certificateId = i.CertificateId,
            startDate = i.StartDate,
            completedAt = i.CompletedAt
        }));
    }

    [HttpDelete("courses/{id:guid}")]
    public async Task<IActionResult> DeleteCourse(Guid id)
    {
        var c = await _db.Courses.FindAsync(id) ?? throw new KeyNotFoundException("Course not found.");
        c.IsDeleted = true;
        c.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
