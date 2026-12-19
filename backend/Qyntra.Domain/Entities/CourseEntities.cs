using Qyntra.Domain.Common;
using Qyntra.Domain.Enums;

namespace Qyntra.Domain.Entities;

public class Course : BaseEntity
{
    public Guid SkillCategoryId { get; set; }
    public SkillCategory SkillCategory { get; set; } = null!;

    public Guid? InstructorId { get; set; }
    public ApplicationUser? Instructor { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Beginner;
    public double EstimatedHours { get; set; } = 6;
    public bool IsPublished { get; set; } = true;
    public int PassingScore { get; set; } = 75;

    public ICollection<CourseModule> Modules { get; set; } = new List<CourseModule>();
    public ICollection<CourseEnrollment> Enrollments { get; set; } = new List<CourseEnrollment>();
}

public class CourseModule : BaseEntity
{
    public Guid CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int OrderIndex { get; set; }

    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
}

public class Lesson : BaseEntity
{
    public Guid ModuleId { get; set; }
    public CourseModule Module { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? VideoUrl { get; set; }
    public string? PdfResourceUrl { get; set; }
    public int DurationMinutes { get; set; } = 15;
    public int OrderIndex { get; set; }
}

public class CourseEnrollment : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public double ProgressPercentage { get; set; }
    public bool IsBookmarked { get; set; }
    public bool IsCompleted { get; set; }

    public ICollection<LearningProgress> LessonProgress { get; set; } = new List<LearningProgress>();
}

public class LearningProgress : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;

    public Guid EnrollmentId { get; set; }
    public CourseEnrollment Enrollment { get; set; } = null!;

    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int TimeSpentMinutes { get; set; }
}
