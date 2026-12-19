using Qyntra.Domain.Common;
using Qyntra.Domain.Enums;

namespace Qyntra.Domain.Entities;

public class SkillCategory : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IconName { get; set; } = "Code2";
    public int DisplayOrder { get; set; }

    public ICollection<Skill> Skills { get; set; } = new List<Skill>();
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public class Skill : BaseEntity
{
    public Guid SkillCategoryId { get; set; }
    public SkillCategory SkillCategory { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsPopular { get; set; }

    public ICollection<Assessment> Assessments { get; set; } = new List<Assessment>();
    public ICollection<CodingProblem> CodingProblems { get; set; } = new List<CodingProblem>();
}

public class Assessment : BaseEntity
{
    public Guid SkillId { get; set; }
    public Skill Skill { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Beginner;
    public int DurationMinutes { get; set; } = 20;
    public int PassingPercentage { get; set; } = 70;
    public bool IsAIGenerated { get; set; }
    public bool IsPublished { get; set; } = true;

    public ICollection<AssessmentQuestion> Questions { get; set; } = new List<AssessmentQuestion>();
    public ICollection<AssessmentAttempt> Attempts { get; set; } = new List<AssessmentAttempt>();
}

public class AssessmentQuestion : BaseEntity
{
    public Guid AssessmentId { get; set; }
    public Assessment Assessment { get; set; } = null!;

    public string QuestionText { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; } = QuestionType.MultipleChoice;
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Beginner;
    public string Topic { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public string? CorrectShortAnswer { get; set; }
    public int OrderIndex { get; set; }
    public int Points { get; set; } = 1;

    public ICollection<QuestionOption> Options { get; set; } = new List<QuestionOption>();
    public ICollection<UserAnswer> UserAnswers { get; set; } = new List<UserAnswer>();
}

public class QuestionOption : BaseEntity
{
    public Guid QuestionId { get; set; }
    public AssessmentQuestion Question { get; set; } = null!;

    public string OptionText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int OrderIndex { get; set; }
}

public class AssessmentAttempt : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid AssessmentId { get; set; }
    public Assessment Assessment { get; set; } = null!;

    public AttemptStatus Status { get; set; } = AttemptStatus.InProgress;
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public int TimeTakenSeconds { get; set; }
    public int TotalQuestions { get; set; }
    public int CorrectAnswers { get; set; }
    public int IncorrectAnswers { get; set; }
    public int UnansweredQuestions { get; set; }
    public double PercentageScore { get; set; }
    public string? TopicBreakdownJson { get; set; }
    public string? AIAnalysisJson { get; set; }

    public ICollection<UserAnswer> UserAnswers { get; set; } = new List<UserAnswer>();
}

public class UserAnswer : BaseEntity
{
    public Guid AttemptId { get; set; }
    public AssessmentAttempt Attempt { get; set; } = null!;

    public Guid QuestionId { get; set; }
    public AssessmentQuestion Question { get; set; } = null!;

    public Guid? SelectedOptionId { get; set; }
    public string? ShortAnswerText { get; set; }
    public bool IsCorrect { get; set; }
    public bool IsMarkedForReview { get; set; }
    public string? AIEvaluationFeedback { get; set; }
}
