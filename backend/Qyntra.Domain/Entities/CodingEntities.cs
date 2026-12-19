using Qyntra.Domain.Common;
using Qyntra.Domain.Enums;

namespace Qyntra.Domain.Entities;

public class CodingProblem : BaseEntity
{
    public Guid SkillId { get; set; }
    public Skill Skill { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Beginner;
    public string Constraints { get; set; } = string.Empty;
    public string ExamplesJson { get; set; } = "[]";
    public string TestCasesJson { get; set; } = "[]";
    public string StarterCodeJson { get; set; } = "{}";
    public int TimeLimitMs { get; set; } = 3000;
    public int MemoryLimitMb { get; set; } = 128;
    public bool IsPublished { get; set; } = true;

    public ICollection<CodingSubmission> Submissions { get; set; } = new List<CodingSubmission>();
}

public class CodingSubmission : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid ProblemId { get; set; }
    public CodingProblem Problem { get; set; } = null!;

    public string Language { get; set; } = "javascript";
    public string SourceCode { get; set; } = string.Empty;
    public SubmissionStatus Status { get; set; } = SubmissionStatus.Pending;
    public string? Output { get; set; }
    public string? ErrorMessage { get; set; }
    public int ExecutionTimeMs { get; set; }
    public int PassedTestCases { get; set; }
    public int TotalTestCases { get; set; }
    public string? TestCaseResultsJson { get; set; }
}
