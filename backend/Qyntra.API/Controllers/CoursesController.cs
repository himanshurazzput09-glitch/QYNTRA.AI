using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Qyntra.Application.DTOs;
using Qyntra.Application.Interfaces;
using Qyntra.Domain.Entities;
using Qyntra.Domain.Enums;
using Qyntra.Infrastructure.Data;

namespace Qyntra.API.Controllers;

[ApiController]
[Route("api/courses")]
public class CoursesController : ControllerBase
{
    private readonly QyntraDbContext _db;
    private readonly IGeminiAIService _ai;
    private readonly IMemoryCache _cache;
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;

    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public CoursesController(
        QyntraDbContext db,
        IGeminiAIService ai,
        IMemoryCache cache,
        IHttpClientFactory httpFactory,
        IConfiguration config)
    {
        _db = db;
        _ai = ai;
        _cache = cache;
        _httpFactory = httpFactory;
        _config = config;
    }

    private sealed record CachedTestQuestion(string QuestionText, string Topic, List<string> Options, int CorrectOption, string Explanation);
    private sealed record CachedCourseTest(Guid UserId, Guid CourseId, int PassingScore, List<CachedTestQuestion> Questions);

    private static List<Lesson> OrderedLessons(Course course) =>
        course.Modules
            .OrderBy(m => m.OrderIndex)
            .SelectMany(m => m.Lessons.OrderBy(l => l.OrderIndex))
            .ToList();

    private static double ClampProgress(int completedDistinct, int totalLessons)
    {
        if (totalLessons <= 0) return 0;
        return Math.Min(100, Math.Round((double)completedDistinct / totalLessons * 100, 1));
    }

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
            ? await _db.CourseEnrollments.Include(e => e.LessonProgress).Where(e => e.UserId == userId.Value).AsNoTracking().ToListAsync()
            : new List<CourseEnrollment>();

        return Ok(courses.Select(c =>
        {
            var enr = enrollments.FirstOrDefault(e => e.CourseId == c.Id);
            var totalLessons = c.Modules.Sum(m => m.Lessons.Count);
            var validLessonIds = c.Modules.SelectMany(m => m.Lessons).Select(l => l.Id).ToHashSet();
            var completedDistinct = enr == null
                ? 0
                : enr.LessonProgress.Where(p => p.IsCompleted && validLessonIds.Contains(p.LessonId)).Select(p => p.LessonId).Distinct().Count();
            var safeProgress = enr == null ? 0 : ClampProgress(completedDistinct, totalLessons);
            return new CourseDto(
                c.Id, c.SkillCategoryId, c.SkillCategory.Name, c.Instructor?.FullName,
                c.Title, c.Slug, c.Summary, c.Description, c.ThumbnailUrl,
                c.Difficulty.ToString(), c.EstimatedHours,
                c.Modules.Count, totalLessons,
                enr != null, enr?.IsBookmarked ?? false, safeProgress, enr?.IsCompleted ?? false,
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

        var validLessonIds = course.Modules.SelectMany(m => m.Lessons).Select(l => l.Id).ToHashSet();
        var completedLessonIds = enr?.LessonProgress.Where(lp => lp.IsCompleted && validLessonIds.Contains(lp.LessonId)).Select(lp => lp.LessonId).ToHashSet() ?? new HashSet<Guid>();
        var safeProgress = enr == null ? 0 : ClampProgress(completedLessonIds.Count, validLessonIds.Count);

        return Ok(new CourseDetailDto(
            course.Id, course.SkillCategory.Name, course.Instructor?.FullName,
            course.Title, course.Slug, course.Summary, course.Description,
            course.Difficulty.ToString(), course.EstimatedHours, course.PassingScore,
            enr != null, enr?.IsBookmarked ?? false, safeProgress, enr?.IsCompleted ?? false,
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

        var ordered = OrderedLessons(course);
        var lesson = ordered.FirstOrDefault(l => l.Id == lessonId)
            ?? throw new KeyNotFoundException("Lesson not found.");

        // Enforce sequential topic-by-topic learning: previous lessons must be completed first
        var completedSet = enr.LessonProgress.Where(p => p.IsCompleted).Select(p => p.LessonId).ToHashSet();
        var idx = ordered.FindIndex(l => l.Id == lessonId);
        if (idx > 0 && ordered.Take(idx).Any(prev => !completedSet.Contains(prev.Id)))
        {
            return BadRequest(new { message = "Please read and complete the previous topic first." });
        }

        var lp = enr.LessonProgress.FirstOrDefault(p => p.LessonId == lessonId);
        if (lp == null)
        {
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

        completedSet.Add(lessonId);
        var totalLessons = ordered.Count;
        var completedCount = ordered.Count(l => completedSet.Contains(l.Id));
        enr.ProgressPercentage = ClampProgress(completedCount, totalLessons);

        // Certificate is NO longer issued automatically here — students must pass the Final Course Test first!
        var allLessonsCompleted = totalLessons > 0 && completedCount >= totalLessons;

        await _db.SaveChangesAsync();
        return Ok(new
        {
            progressPercentage = enr.ProgressPercentage,
            isCompleted = enr.IsCompleted,
            allLessonsCompleted,
            finalTestUnlocked = allLessonsCompleted
        });
    }

    [Authorize]
    [HttpGet("{courseId:guid}/lessons/{lessonId:guid}/study")]
    public async Task<ActionResult<LessonStudyGuideDto>> GetLessonStudyGuide(Guid courseId, Guid lessonId)
    {
        var course = await _db.Courses
            .Include(c => c.SkillCategory)
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == courseId)
            ?? throw new KeyNotFoundException("Course not found.");

        var lesson = course.Modules.SelectMany(m => m.Lessons).FirstOrDefault(l => l.Id == lessonId)
            ?? throw new KeyNotFoundException("Lesson not found.");

        var cacheKey = $"study:{lessonId}";
        if (_cache.TryGetValue(cacheKey, out LessonStudyGuideDto? cached) && cached != null)
            return Ok(cached);

        LessonStudyGuideDto? guide = null;
        var apiKey = _config["Gemini:ApiKey"] ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            try
            {
                var model = _config["Gemini:Model"] ?? "gemini-3.1-flash-lite";
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey.Trim()}";
                var prompt = $@"Create clear, thorough, student-friendly reading notes for a course topic.
Course: {course.Title} ({course.Difficulty})
Topic/Lesson: {lesson.Title}
Summary from syllabus: {lesson.Content}

Return ONLY valid JSON with:
{{
  ""overview"": ""2-3 clear sentences introducing what this topic is and why it matters"",
  ""sections"": [
    {{ ""heading"": ""Core Concepts"", ""body"": ""4-6 sentences explaining fundamentals clearly in simple English"" }},
    {{ ""heading"": ""How It Works Step by Step"", ""body"": ""4-6 sentences explaining the workflow or mechanism step by step"" }},
    {{ ""heading"": ""Common Mistakes to Avoid"", ""body"": ""3-4 sentences explaining typical beginner errors and best practices"" }}
  ],
  ""realWorldExample"": ""A concrete, practical industry example or short snippet showing how this is used in real jobs"",
  ""keyTakeaways"": [""point 1"", ""point 2"", ""point 3"", ""point 4""],
  ""practiceTask"": ""One short hands-on mini exercise the student can try right now""
}}";

                var client = _httpFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(25);
                var resp = await client.PostAsJsonAsync(url, new
                {
                    contents = new[] { new { parts = new[] { new { text = prompt } } } },
                    generationConfig = new { temperature = 0.5, responseMimeType = "application/json" }
                });
                if (resp.IsSuccessStatusCode)
                {
                    using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
                    var raw = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
                    if (!string.IsNullOrWhiteSpace(raw))
                    {
                        var parsed = JsonSerializer.Deserialize<LessonStudyGuideDto>(raw, JsonOpts);
                        if (parsed != null && !string.IsNullOrWhiteSpace(parsed.Overview) && parsed.Sections?.Count > 0)
                        {
                            guide = parsed with { LessonId = lesson.Id, LessonTitle = lesson.Title };
                        }
                    }
                }
            }
            catch
            {
                // fall back to structured notes below
            }
        }

        guide ??= new LessonStudyGuideDto(
            lesson.Id,
            lesson.Title,
            $"{lesson.Content} In this topic inside {course.Title}, you will learn the foundational concepts, why they matter in real-world projects, and how to apply them confidently.",
            new List<StudySectionDto>
            {
                new("1. Core Concept & Purpose", $"'{lesson.Title}' is a key building block of {course.Title}. Mastering this topic helps you solve practical problems reliably, communicate clearly with teams, and build stronger fundamentals for advanced modules."),
                new("2. Step-by-Step Workflow", $"Start by understanding the goal of {lesson.Title}. Next, break the task into small verifiable inputs, processing rules, and expected outputs. Finally, test edge cases and review your work for clarity, accuracy, and maintainability."),
                new("3. Common Mistakes & Best Practices", "Avoid jumping straight to shortcuts without understanding the basics. Document your reasoning, double-check assumptions against real requirements, and practice with small examples until the workflow becomes natural.")
            },
            $"Real-world scenario: Imagine you are working on a team delivering a {course.SkillCategory.Name} project. Before moving to deployment or final review, you apply '{lesson.Title}' to make sure the solution is accurate, secure, and easy for others to maintain.",
            new List<string>
            {
                $"Understand the purpose and core principles behind {lesson.Title}.",
                "Follow a clear, structured step-by-step workflow instead of guessing.",
                "Verify outputs against real requirements and edge cases.",
                "Review notes carefully before taking the Final Course Test."
            },
            $"Write a 3–4 line summary of '{lesson.Title}' in your own words and list one real-life problem where you would use it."
        );

        _cache.Set(cacheKey, guide, TimeSpan.FromHours(12));
        return Ok(guide);
    }

    [Authorize]
    [HttpGet("{courseId:guid}/final-test")]
    public async Task<ActionResult<CourseFinalTestDto>> GetFinalTest(Guid courseId)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var course = await _db.Courses
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == courseId)
            ?? throw new KeyNotFoundException("Course not found.");

        var enr = await _db.CourseEnrollments
            .Include(e => e.LessonProgress)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId);

        var ordered = OrderedLessons(course);
        var completedSet = enr?.LessonProgress.Where(p => p.IsCompleted).Select(p => p.LessonId).ToHashSet() ?? new HashSet<Guid>();
        if (enr == null || (ordered.Count > 0 && ordered.Any(l => !completedSet.Contains(l.Id))))
        {
            return BadRequest(new { message = "Complete all course topics one by one before unlocking the Final Test." });
        }

        var rawQuestions = await _ai.GenerateAssessmentQuestionsAsync(course.Title, course.Difficulty, 5);
        var mcqs = rawQuestions
            .Where(q => q.Type == QuestionType.MultipleChoice && q.Options.Count >= 2)
            .Take(5)
            .ToList();

        if (mcqs.Count == 0)
        {
            return StatusCode(503, new { message = "Could not generate quiz questions right now. Please retry in a moment." });
        }

        var cachedQuestions = mcqs.Select(q =>
        {
            var opts = q.Options.Select(o => o.Text).ToList();
            var correctIdx = q.Options.FindIndex(o => o.IsCorrect);
            if (correctIdx < 0) correctIdx = 0;
            return new CachedTestQuestion(q.QuestionText, q.Topic, opts, correctIdx, q.Explanation);
        }).ToList();

        var passing = course.PassingScore > 0 ? Math.Min(course.PassingScore, 75) : 70;
        var testId = Guid.NewGuid();
        _cache.Set($"coursetest:{testId}", new CachedCourseTest(userId, courseId, passing, cachedQuestions), TimeSpan.FromMinutes(60));

        return Ok(new CourseFinalTestDto(
            testId,
            course.Id,
            course.Title,
            passing,
            cachedQuestions.Select((q, i) => new CourseTestQuestionDto(i, q.QuestionText, q.Topic, q.Options)).ToList()
        ));
    }

    [Authorize]
    [HttpPost("{courseId:guid}/final-test/submit")]
    public async Task<ActionResult<CourseTestResultDto>> SubmitFinalTest(Guid courseId, [FromBody] SubmitCourseTestRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!_cache.TryGetValue($"coursetest:{request.TestId}", out CachedCourseTest? test) ||
            test == null || test.UserId != userId || test.CourseId != courseId)
        {
            return BadRequest(new { message = "Test session expired. Please start a fresh Final Test." });
        }

        var course = await _db.Courses
            .Include(c => c.Modules).ThenInclude(m => m.Lessons)
            .FirstOrDefaultAsync(c => c.Id == courseId)
            ?? throw new KeyNotFoundException("Course not found.");

        var enr = await _db.CourseEnrollments
            .Include(e => e.LessonProgress)
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId);

        var ordered = OrderedLessons(course);
        var completedSet = enr?.LessonProgress.Where(p => p.IsCompleted).Select(p => p.LessonId).ToHashSet() ?? new HashSet<Guid>();
        if (enr == null || (ordered.Count > 0 && ordered.Any(l => !completedSet.Contains(l.Id))))
        {
            return BadRequest(new { message = "Complete all course topics before submitting the Final Test." });
        }

        int correctCount = 0;
        var feedback = new List<CourseTestFeedbackItem>();
        for (int i = 0; i < test.Questions.Count; i++)
        {
            var q = test.Questions[i];
            var selected = request.Answers.TryGetValue(i, out var s) ? s : -1;
            var isCorrect = selected == q.CorrectOption;
            if (isCorrect) correctCount++;
            feedback.Add(new CourseTestFeedbackItem(i, q.QuestionText, selected, q.CorrectOption, isCorrect, q.Explanation));
        }

        var total = test.Questions.Count;
        var scorePct = total == 0 ? 0 : (int)Math.Round((double)correctCount / total * 100);
        var passed = scorePct >= test.PassingScore;
        bool certIssued = false;

        if (passed)
        {
            enr.ProgressPercentage = 100;
            enr.IsCompleted = true;
            enr.CompletedAt ??= DateTime.UtcNow;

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
                    Score = scorePct,
                    VerificationCode = $"VER-{Guid.NewGuid().ToString("N")[..10].ToUpper()}",
                    IsValid = true
                });
                _db.Notifications.Add(new Notification
                {
                    UserId = userId,
                    Type = NotificationType.CertificateGenerated,
                    Title = "Course Certificate Issued",
                    Message = $"Congratulations! You completed {course.Title} with {scorePct}% on the final test and earned a verified certificate.",
                    ActionUrl = "/dashboard/certificates"
                });
            }
            certIssued = true;
            await _db.SaveChangesAsync();
        }

        _cache.Remove($"coursetest:{request.TestId}");

        return Ok(new CourseTestResultDto(
            scorePct,
            correctCount,
            total,
            test.PassingScore,
            passed,
            certIssued,
            passed
                ? $"Congratulations! You passed with {scorePct}%. Your verified Course Certificate is ready!"
                : $"You scored {scorePct}% (need {test.PassingScore}% to pass). Review the explanations below and retake the test!",
            feedback
        ));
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
