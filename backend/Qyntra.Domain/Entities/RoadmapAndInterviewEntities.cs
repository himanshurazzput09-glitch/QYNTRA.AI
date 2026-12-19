using Qyntra.Domain.Common;
using Qyntra.Domain.Enums;

namespace Qyntra.Domain.Entities;

public class LearningRoadmap : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public string CareerGoal { get; set; } = string.Empty;
    public DifficultyLevel CurrentLevel { get; set; } = DifficultyLevel.Beginner;
    public int DailyMinutes { get; set; } = 60;
    public string LearningPreference { get; set; } = "Hands-on Projects & Practice";
    public string Summary { get; set; } = string.Empty;
    public int EstimatedWeeks { get; set; } = 8;
    public bool IsActive { get; set; } = true;

    public ICollection<RoadmapItem> Items { get; set; } = new List<RoadmapItem>();
}

public class RoadmapItem : BaseEntity
{
    public Guid RoadmapId { get; set; }
    public LearningRoadmap Roadmap { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string TopicsJson { get; set; } = "[]";
    public string SubtopicsJson { get; set; } = "[]";
    public double EstimatedDurationHours { get; set; } = 6;
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Beginner;
    public RoadmapItemStatus Status { get; set; } = RoadmapItemStatus.NotStarted;
    public int OrderIndex { get; set; }
    public string PracticeQuestionsJson { get; set; } = "[]";
    public string ResourcesJson { get; set; } = "[]";
}

public class InterviewCategory : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }

    public ICollection<InterviewRole> Roles { get; set; } = new List<InterviewRole>();
}

public class InterviewRole : BaseEntity
{
    public Guid CategoryId { get; set; }
    public InterviewCategory Category { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string DefaultSkillsCsv { get; set; } = string.Empty;
    public bool IsPopular { get; set; }
}

public class InterviewSession : BaseEntity
{
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public string Category { get; set; } = string.Empty;
    public string JobRole { get; set; } = string.Empty;
    public string InterviewType { get; set; } = "Mixed";
    public string ExperienceLevel { get; set; } = "0-1 Years";
    public string? SpecificSkills { get; set; }
    public string? JobDescription { get; set; }
    public string? CompanyType { get; set; }
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Beginner;
    public AttemptStatus Status { get; set; } = AttemptStatus.InProgress;
    public double OverallScore { get; set; }
    public string? FeedbackSummary { get; set; }
    public string? StrengthsJson { get; set; }
    public string? WeaknessesJson { get; set; }
    public string? RecommendationsJson { get; set; }
    public DateTime? CompletedAt { get; set; }

    public ICollection<InterviewQuestion> Questions { get; set; } = new List<InterviewQuestion>();
}

public class InterviewQuestion : BaseEntity
{
    public Guid SessionId { get; set; }
    public InterviewSession Session { get; set; } = null!;

    public string QuestionText { get; set; } = string.Empty;
    public string ExpectedKeyPoints { get; set; } = string.Empty;
    public string TopicTag { get; set; } = "General";
    public int OrderIndex { get; set; }

    public InterviewAnswer? Answer { get; set; }
}

public class InterviewAnswer : BaseEntity
{
    public Guid QuestionId { get; set; }
    public InterviewQuestion Question { get; set; } = null!;

    public string UserAnswerText { get; set; } = string.Empty;
    public double ScoreOutOf10 { get; set; }
    public double TechnicalScore { get; set; }
    public double CommunicationScore { get; set; }
    public double OverallScore { get; set; }
    public string TechnicalFeedback { get; set; } = string.Empty;
    public string CommunicationFeedback { get; set; } = string.Empty;
    public string SuggestedImprovedAnswer { get; set; } = string.Empty;
    public string MissingPointsJson { get; set; } = "[]";
    public string MistakesJson { get; set; } = "[]";
    public string SuggestionsJson { get; set; } = "[]";
}
