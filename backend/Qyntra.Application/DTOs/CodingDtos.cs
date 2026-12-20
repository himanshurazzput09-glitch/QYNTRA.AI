using System.ComponentModel.DataAnnotations;

namespace Qyntra.Application.DTOs;

public record CodingProblemDto(
    Guid Id,
    Guid SkillId,
    string SkillName,
    string Title,
    string Slug,
    string Description,
    string Difficulty,
    string Constraints,
    string ExamplesJson,
    string StarterCodeJson,
    int TimeLimitMs,
    int MemoryLimitMb
);

public record RunCodeRequest(
    [Required] Guid ProblemId,
    [Required] string Language,
    [Required] string SourceCode,
    bool IsSubmit = false
);

public record TestCaseResultDto(
    int Index,
    string Input,
    string ExpectedOutput,
    string ActualOutput,
    bool Passed,
    int ExecutionTimeMs,
    string? Error
);

public record CodingSubmissionResultDto(
    Guid? SubmissionId,
    string Status,
    int PassedTestCases,
    int TotalTestCases,
    int ExecutionTimeMs,
    string? Output,
    string? ErrorMessage,
    List<TestCaseResultDto> TestCases,
    DateTime CreatedAt
);

public record GenerateCodingProblemRequest(
    string Topic = "Arrays & Hashing",
    string Difficulty = "Intermediate"
);

public record GeneratedCodingProblemPayload(
    string Title,
    string Description,
    string Constraints,
    string ExamplesJson,
    string TestCasesJson,
    string StarterCodeJson
);
