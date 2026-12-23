using System.ComponentModel.DataAnnotations;
using Qyntra.Domain.Enums;

namespace Qyntra.Application.DTOs;

public record CourseDto(
    Guid Id,
    Guid SkillCategoryId,
    string CategoryName,
    string? InstructorName,
    string Title,
    string Slug,
    string Summary,
    string Description,
    string? ThumbnailUrl,
    string Difficulty,
    double EstimatedHours,
    int ModuleCount,
    int LessonCount,
    bool IsEnrolled,
    bool IsBookmarked,
    double ProgressPercentage,
    bool IsCompleted,
    bool IsPublished
);

public record CourseDetailDto(
    Guid Id,
    string CategoryName,
    string? InstructorName,
    string Title,
    string Slug,
    string Summary,
    string Description,
    string Difficulty,
    double EstimatedHours,
    int PassingScore,
    bool IsEnrolled,
    bool IsBookmarked,
    double ProgressPercentage,
    bool IsCompleted,
    List<CourseModuleDto> Modules
);

public record CourseModuleDto(
    Guid Id,
    string Title,
    string Description,
    int OrderIndex,
    List<LessonDto> Lessons
);

public record LessonDto(
    Guid Id,
    string Title,
    string Content,
    string? VideoUrl,
    string? PdfResourceUrl,
    int DurationMinutes,
    int OrderIndex,
    bool IsCompleted
);

public record CreateCourseRequest(
    [Required] Guid SkillCategoryId,
    [Required, MinLength(3)] string Title,
    [Required] string Summary,
    [Required] string Description,
    DifficultyLevel Difficulty,
    double EstimatedHours,
    int PassingScore = 75,
    bool IsPublished = true
);

public record CreateModuleRequest(
    [Required] string Title,
    string Description,
    int OrderIndex
);

public record CreateLessonRequest(
    [Required] string Title,
    [Required] string Content,
    string? VideoUrl,
    string? PdfResourceUrl,
    int DurationMinutes,
    int OrderIndex
);

public record StudySectionDto(
    string Heading,
    string Body
);

public record LessonStudyGuideDto(
    Guid LessonId,
    string LessonTitle,
    string Overview,
    List<StudySectionDto> Sections,
    string RealWorldExample,
    List<string> KeyTakeaways,
    string PracticeTask
);

public record CourseTestQuestionDto(
    int Index,
    string QuestionText,
    string Topic,
    List<string> Options
);

public record CourseFinalTestDto(
    Guid TestId,
    Guid CourseId,
    string CourseTitle,
    int PassingScore,
    List<CourseTestQuestionDto> Questions
);

public record SubmitCourseTestRequest(
    [Required] Guid TestId,
    [Required] Dictionary<int, int> Answers
);

public record CourseTestFeedbackItem(
    int Index,
    string QuestionText,
    int SelectedOption,
    int CorrectOption,
    bool IsCorrect,
    string Explanation
);

public record CourseTestResultDto(
    int ScorePercentage,
    int CorrectCount,
    int TotalCount,
    int PassingScore,
    bool Passed,
    bool CertificateIssued,
    string Message,
    List<CourseTestFeedbackItem> Feedback
);
