namespace Qyntra.Domain.Enums;

public enum DifficultyLevel
{
    Beginner = 1,
    Intermediate = 2,
    Advanced = 3
}

public enum QuestionType
{
    MultipleChoice = 1,
    TrueFalse = 2,
    ShortAnswer = 3
}

public enum AttemptStatus
{
    InProgress = 1,
    Completed = 2,
    TimedOut = 3
}

public enum SubmissionStatus
{
    Pending = 1,
    Accepted = 2,
    WrongAnswer = 3,
    CompilationError = 4,
    RuntimeError = 5,
    TimeLimitExceeded = 6
}

public enum RoadmapItemStatus
{
    NotStarted = 1,
    InProgress = 2,
    Completed = 3
}

public enum NotificationType
{
    AssessmentCompleted = 1,
    NewCourseAvailable = 2,
    LearningReminder = 3,
    NewAIRecommendation = 4,
    CertificateGenerated = 5,
    Account = 6
}
