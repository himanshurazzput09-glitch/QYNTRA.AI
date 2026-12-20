using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Qyntra.Application.DTOs;
using Qyntra.Application.Interfaces;
using Qyntra.Domain.Entities;
using Qyntra.Domain.Enums;
using Qyntra.Infrastructure.Data;

namespace Qyntra.API.Controllers;

[ApiController]
[Route("api/coding")]
public class CodingController : ControllerBase
{
    private readonly QyntraDbContext _db;
    private readonly ISandboxedCodeRunner _runner;
    private readonly IGeminiAIService _ai;

    public CodingController(QyntraDbContext db, ISandboxedCodeRunner runner, IGeminiAIService ai)
    {
        _db = db;
        _runner = runner;
        _ai = ai;
    }

    [HttpGet("problems")]
    public async Task<ActionResult<List<CodingProblemDto>>> GetProblems()
    {
        var problems = await _db.CodingProblems
            .Include(p => p.Skill)
            .Where(p => p.IsPublished)
            .AsNoTracking()
            .ToListAsync();

        return Ok(problems.Select(p => new CodingProblemDto(
            p.Id, p.SkillId, p.Skill.Name, p.Title, p.Slug, p.Description,
            p.Difficulty.ToString(), p.Constraints, p.ExamplesJson, p.StarterCodeJson,
            p.TimeLimitMs, p.MemoryLimitMb
        )).ToList());
    }

    [HttpGet("problems/{id:guid}")]
    public async Task<ActionResult<CodingProblemDto>> GetProblem(Guid id)
    {
        var p = await _db.CodingProblems.Include(x => x.Skill).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Coding problem not found.");

        return Ok(new CodingProblemDto(
            p.Id, p.SkillId, p.Skill.Name, p.Title, p.Slug, p.Description,
            p.Difficulty.ToString(), p.Constraints, p.ExamplesJson, p.StarterCodeJson,
            p.TimeLimitMs, p.MemoryLimitMb
        ));
    }

    [Authorize]
    [HttpPost("generate")]
    public async Task<ActionResult<CodingProblemDto>> GenerateProblem([FromBody] GenerateCodingProblemRequest request)
    {
        var topic = string.IsNullOrWhiteSpace(request.Topic) ? "Data Structures" : request.Topic.Trim();
        var diffStr = string.IsNullOrWhiteSpace(request.Difficulty) ? "Intermediate" : request.Difficulty.Trim();
        var difficulty = Enum.TryParse<DifficultyLevel>(diffStr, true, out var parsedDiff)
            ? parsedDiff
            : DifficultyLevel.Intermediate;

        var existingTitles = await _db.CodingProblems.AsNoTracking().Select(p => p.Title).ToListAsync();
        var generated = await _ai.GenerateCodingProblemAsync(topic, difficulty.ToString(), existingTitles);

        var topicLower = topic.ToLowerInvariant();
        var allSkills = await _db.Skills.AsNoTracking().ToListAsync();
        var skill = allSkills.FirstOrDefault(s => s.Name.Equals(topic, StringComparison.OrdinalIgnoreCase))
            ?? allSkills.FirstOrDefault(s => topicLower.Contains(s.Name.ToLowerInvariant()) || s.Name.ToLowerInvariant().Contains(topicLower))
            ?? allSkills.FirstOrDefault(s => s.Slug == "data-structures" || s.Slug == "algorithms")
            ?? allSkills.First();

        var slugBase = string.Concat(generated.Title.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-')).Trim('-');
        var slug = $"{slugBase}-{Guid.NewGuid().ToString("N")[..6]}";

        var entity = new CodingProblem
        {
            SkillId = skill.Id,
            Title = generated.Title,
            Slug = slug,
            Description = generated.Description,
            Difficulty = difficulty,
            Constraints = generated.Constraints,
            ExamplesJson = generated.ExamplesJson,
            TestCasesJson = generated.TestCasesJson,
            StarterCodeJson = generated.StarterCodeJson,
            TimeLimitMs = 3000,
            MemoryLimitMb = 128,
            IsPublished = true
        };

        _db.CodingProblems.Add(entity);
        await _db.SaveChangesAsync();

        return Ok(new CodingProblemDto(
            entity.Id, entity.SkillId, skill.Name, entity.Title, entity.Slug, entity.Description,
            entity.Difficulty.ToString(), entity.Constraints, entity.ExamplesJson, entity.StarterCodeJson,
            entity.TimeLimitMs, entity.MemoryLimitMb
        ));
    }

    [Authorize]
    [HttpPost("run")]
    public async Task<ActionResult<CodingSubmissionResultDto>> RunOrSubmit([FromBody] RunCodeRequest request)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var problem = await _db.CodingProblems.FindAsync(request.ProblemId)
            ?? throw new KeyNotFoundException("Coding problem not found.");

        var rawCases = JsonSerializer.Deserialize<List<TestCaseItem>>(problem.TestCasesJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? new List<TestCaseItem>();

        var casesToRun = request.IsSubmit ? rawCases : rawCases.Take(2).ToList();
        var result = await _runner.ExecuteAsync(
            request.Language,
            request.SourceCode,
            casesToRun.Select(c => (c.Input, c.Expected)).ToList(),
            problem.TimeLimitMs
        );

        if (!request.IsSubmit)
            return Ok(result);

        var status = Enum.TryParse<SubmissionStatus>(result.Status, out var st) ? st : SubmissionStatus.RuntimeError;
        var submission = new CodingSubmission
        {
            UserId = userId,
            ProblemId = problem.Id,
            Language = request.Language,
            SourceCode = request.SourceCode,
            Status = status,
            Output = result.Output,
            ErrorMessage = result.ErrorMessage,
            ExecutionTimeMs = result.ExecutionTimeMs,
            PassedTestCases = result.PassedTestCases,
            TotalTestCases = result.TotalTestCases,
            TestCaseResultsJson = JsonSerializer.Serialize(result.TestCases)
        };
        _db.CodingSubmissions.Add(submission);
        await _db.SaveChangesAsync();

        return Ok(result with { SubmissionId = submission.Id });
    }

    [Authorize]
    [HttpGet("submissions/{problemId:guid}")]
    public async Task<ActionResult<List<object>>> GetSubmissions(Guid problemId)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var list = await _db.CodingSubmissions
            .Where(s => s.UserId == userId && s.ProblemId == problemId)
            .OrderByDescending(s => s.CreatedAt)
            .Take(20)
            .AsNoTracking()
            .ToListAsync();

        return Ok(list.Select(s => new
        {
            id = s.Id,
            language = s.Language,
            status = s.Status.ToString(),
            passedTestCases = s.PassedTestCases,
            totalTestCases = s.TotalTestCases,
            executionTimeMs = s.ExecutionTimeMs,
            createdAt = s.CreatedAt
        }));
    }

    private record TestCaseItem(string Input, string Expected);
}
