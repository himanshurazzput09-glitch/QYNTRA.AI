using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Qyntra.Application.DTOs;
using Qyntra.Domain.Entities;
using Qyntra.Domain.Enums;
using Qyntra.Infrastructure.Data;

namespace Qyntra.API.Controllers;

[ApiController]
[Route("api/courses")]
public class CoursesController : ControllerBase
{
    private readonly QyntraDbContext _db;

    public CoursesController(QyntraDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<CourseDto>>> GetCourses(
        [FromQuery] string? search,
        [FromQuery] Guid? categoryId,
        [FromQuery] DifficultyLevel? difficulty)
    {
        Guid? userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;

        var query = _db.Courses
            .Include(c => c.SkillCategory)
            .Include(c => c.Instructor)
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .Where(c => c.IsPublished || User.IsInRole("Admin") || User.IsInRole("Instructor"))
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Title.Contains(search) || c.Summary.Contains(search));
        if (categoryId.HasValue)
            query = query.Where(c => c.SkillCategoryId == categoryId.Value);
        if (difficulty.HasValue)
            query = query.Where(c => c.Difficulty == difficulty.Value);

        var courses = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
        var enrollments = userId.HasValue
            ? await _db.CourseEnrollments.Where(e => e.UserId == userId.Value).AsNoTracking().ToListAsync()
            : new List<CourseEnrollment>();

        return Ok(courses.Select(c =>
        {
            var enr = enrollments.FirstOrDefault(e => e.CourseId == c.Id);
            return new CourseDto(
                c.Id, c.SkillCategoryId, c.SkillCategory.Name, c.Instructor?.FullName,
                c.Title, c.Slug, c.Summary, c.Description, c.ThumbnailUrl,
                c.Difficulty.ToString(), c.EstimatedHours,
                c.Modules.Count, c.Modules.Sum(m => m.Lessons.Count),
                enr != null, enr?.IsBookmarked ?? false, enr?.ProgressPercentage ?? 0, enr?.IsCompleted ?? false,
                c.IsPublished
            );
        }).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CourseDetailDto>> GetCourse(Guid id)
    {
        Guid? userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;
        var course = await _db.Courses
            .Include(c => c.SkillCategory)
            .Include(c => c.Instructor)
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Course not found.");

        var enr = userId.HasValue
            ? await _db.CourseEnrollments.Include(e => e.LessonProgress).AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId.Value && e.CourseId == id)
            : null;

        var completedLessonIds = enr?.LessonProgress.Where(lp => lp.IsCompleted).Select(lp => lp.LessonId).ToHashSet() ?? new HashSet<Guid>();

        return Ok(new CourseDetailDto(
            course.Id, course.SkillCategory.Name, course.Instructor?.FullName,
            course.Title, course.Slug, course.Summary, course.Description,
            course.Difficulty.ToString(), course.EstimatedHours, course.PassingScore,
            enr != null, enr?.IsBookmarked ?? false, enr?.ProgressPercentage ?? 0, enr?.IsCompleted ?? false,
            course.Modules.OrderBy(m => m.OrderIndex).Select(m => new CourseModuleDto(
                m.Id, m.Title, m.Description, m.OrderIndex,
                m.Lessons.OrderBy(l => l.OrderIndex).Select(l => new LessonDto(
                    l.Id, l.Title, l.Content, l.VideoUrl, l.PdfResourceUrl, l.DurationMinutes, l.OrderIndex,
                    completedLessonIds.Contains(l.Id)
                )).ToList()
            )).ToList()
        ));
    }

    [Authorize]
    [HttpPost("{id:guid}/enroll")]
    public async Task<IActionResult> Enroll(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var course = await _db.Courses.FindAsync(id) ?? throw new KeyNotFoundException("Course not found.");

        var existing = await _db.CourseEnrollments.FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == id);
        if (existing == null)
        {
            _db.CourseEnrollments.Add(new CourseEnrollment { UserId = userId, CourseId = id });
            await _db.SaveChangesAsync();
        }
        return Ok(new { enrolled = true, courseId = course.Id });
    }

    [Authorize]
    [HttpPost("{id:guid}/bookmark")]
    public async Task<IActionResult> ToggleBookmark(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var enr = await _db.CourseEnrollments.FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == id);
        if (enr == null)
        {
            enr = new CourseEnrollment { UserId = userId, CourseId = id, IsBookmarked = true };
            _db.CourseEnrollments.Add(enr);
        }
        else
        {
            enr.IsBookmarked = !enr.IsBookmarked;
        }
        await _db.SaveChangesAsync();
        return Ok(new { isBookmarked = enr.IsBookmarked });
    }

    [Authorize]
    [HttpPost("{courseId:guid}/lessons/{lessonId:guid}/complete")]
    public async Task<IActionResult> CompleteLesson(Guid courseId, Guid lessonId)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var course = await _db.Courses
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .FirstOrDefaultAsync(c => c.Id == courseId)
            ?? throw new KeyNotFoundException("Course not found.");

        var enr = await _db.CourseEnrollments
            .Include(e => e.LessonProgress)
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId);

        if (enr == null)
        {
            enr = new CourseEnrollment { UserId = userId, CourseId = courseId };
            _db.CourseEnrollments.Add(enr);
            await _db.SaveChangesAsync();
        }

        var lp = enr.LessonProgress.FirstOrDefault(p => p.LessonId == lessonId);
        if (lp == null)
        {
            var lesson = course.Modules.SelectMany(m => m.Lessons).FirstOrDefault(l => l.Id == lessonId)
                ?? throw new KeyNotFoundException("Lesson not found.");

            lp = new LearningProgress
            {
                UserId = userId,
                EnrollmentId = enr.Id,
                LessonId = lessonId,
                IsCompleted = true,
                CompletedAt = DateTime.UtcNow,
                TimeSpentMinutes = lesson.DurationMinutes
            };
            _db.LearningProgress.Add(lp);
            enr.LessonProgress.Add(lp);

            var profile = await _db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile != null)
            {
                profile.TotalLearningMinutes += lesson.DurationMinutes;
                profile.LastActivityDate = DateTime.UtcNow;
            }
        }
        else if (!lp.IsCompleted)
        {
            lp.IsCompleted = true;
            lp.CompletedAt = DateTime.UtcNow;
        }

        var totalLessons = course.Modules.Sum(m => m.Lessons.Count);
        var completedCount = enr.LessonProgress.Count(p => p.IsCompleted);
        enr.ProgressPercentage = totalLessons == 0 ? 100 : Math.Round((double)completedCount / totalLessons * 100, 1);

        if (enr.ProgressPercentage >= 100 && !enr.IsCompleted)
        {
            enr.IsCompleted = true;
            enr.CompletedAt = DateTime.UtcNow;

            var existingCert = await _db.Certificates.AnyAsync(c => c.UserId == userId && c.CourseId == courseId);
            if (!existingCert)
            {
                var user = await _db.Users.FindAsync(userId);
                _db.Certificates.Add(new Certificate
                {
                    UserId = userId,
                    CourseId = courseId,
                    CertificateNumber = $"QYN-CRS-{DateTime.UtcNow:yyyyMM}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}",
                    StudentName = user?.FullName ?? "Student",
                    Title = course.Title,
                    Score = 100,
                    VerificationCode = $"VER-{Guid.NewGuid().ToString("N")[..10].ToUpper()}",
                    IsValid = true
                });
                _db.Notifications.Add(new Notification
                {
                    UserId = userId,
                    Type = NotificationType.CertificateGenerated,
                    Title = "Course Certificate Issued",
                    Message = $"Congratulations! You completed {course.Title} and earned a verified certificate.",
                    ActionUrl = "/dashboard/certificates"
                });
            }
        }

        await _db.SaveChangesAsync();
        return Ok(new { progressPercentage = enr.ProgressPercentage, isCompleted = enr.IsCompleted });
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost]
    public async Task<ActionResult<CourseDto>> CreateCourse([FromBody] CreateCourseRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var slug = request.Title.ToLowerInvariant().Replace(" ", "-") + "-" + Guid.NewGuid().ToString("N")[..5];
        var course = new Course
        {
            SkillCategoryId = request.SkillCategoryId,
            InstructorId = userId,
            Title = request.Title,
            Slug = slug,
            Summary = request.Summary,
            Description = request.Description,
            Difficulty = request.Difficulty,
            EstimatedHours = request.EstimatedHours,
            PassingScore = request.PassingScore,
            IsPublished = request.IsPublished
        };
        _db.Courses.Add(course);
        await _db.SaveChangesAsync();

        var cat = await _db.SkillCategories.FindAsync(request.SkillCategoryId);
        return Ok(new CourseDto(course.Id, course.SkillCategoryId, cat?.Name ?? "General", null,
            course.Title, course.Slug, course.Summary, course.Description, null,
            course.Difficulty.ToString(), course.EstimatedHours, 0, 0, false, false, 0, false, course.IsPublished));
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost("{courseId:guid}/modules")]
    public async Task<IActionResult> AddModule(Guid courseId, [FromBody] CreateModuleRequest request)
    {
        var course = await _db.Courses.FindAsync(courseId) ?? throw new KeyNotFoundException("Course not found.");
        var mod = new CourseModule { CourseId = course.Id, Title = request.Title, Description = request.Description, OrderIndex = request.OrderIndex };
        _db.CourseModules.Add(mod);
        await _db.SaveChangesAsync();
        return Ok(new { id = mod.Id, mod.Title });
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpPost("modules/{moduleId:guid}/lessons")]
    public async Task<IActionResult> AddLesson(Guid moduleId, [FromBody] CreateLessonRequest request)
    {
        var mod = await _db.CourseModules.FindAsync(moduleId) ?? throw new KeyNotFoundException("Module not found.");
        var lesson = new Lesson
        {
            ModuleId = mod.Id,
            Title = request.Title,
            Content = request.Content,
            VideoUrl = request.VideoUrl,
            PdfResourceUrl = request.PdfResourceUrl,
            DurationMinutes = request.DurationMinutes,
            OrderIndex = request.OrderIndex
        };
        _db.Lessons.Add(lesson);
        await _db.SaveChangesAsync();
        return Ok(new { id = lesson.Id, lesson.Title });
    }

    [Authorize(Roles = "Admin,Instructor")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCourse(Guid id)
    {
        var course = await _db.Courses.FindAsync(id) ?? throw new KeyNotFoundException("Course not found.");
        course.IsDeleted = true;
        course.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
