using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Qyntra.Application.DTOs;
using Qyntra.Application.Interfaces;
using Qyntra.Domain.Enums;

namespace Qyntra.Infrastructure.Services;

public class GeminiAIService : IGeminiAIService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<GeminiAIService> _logger;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public GeminiAIService(HttpClient http, IConfiguration config, ILogger<GeminiAIService> logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    private async Task<string?> CallGeminiAsync(string prompt)
    {
        var apiKey = _config["Gemini:ApiKey"] ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
            return null;

        var model = _config["Gemini:Model"] ?? "gemini-3.1-flash-lite";
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        var payload = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            },
            generationConfig = new
            {
                temperature = 0.85,
                responseMimeType = "application/json"
            }
        };

        try
        {
            var resp = await _http.PostAsJsonAsync(url, payload);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("Gemini API returned status {Status}", resp.StatusCode);
                return null;
            }

            using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
            var text = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            return text;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemini API call failed; falling back to structured engine.");
            return null;
        }
    }

    public async Task<List<(string QuestionText, QuestionType Type, string Topic, string Explanation, List<(string Text, bool IsCorrect)> Options, string? CorrectShortAnswer)>> GenerateAssessmentQuestionsAsync(
        string skillName, DifficultyLevel difficulty, int count)
    {
        var nonce = Guid.NewGuid().ToString("N")[..8];
        var prompt = $@"Generate {count} fresh, unique, non-repeated technical assessment questions for skill '{skillName}' at '{difficulty}' difficulty (Session seed: {nonce}).
Vary the subtopics, scenarios, and phrasing so each test run feels brand new.
Return a JSON array of objects with fields:
questionText (string), type ('MultipleChoice' | 'TrueFalse' | 'ShortAnswer'), topic (string), explanation (string),
options (array of {{ text: string, isCorrect: boolean }} - empty for ShortAnswer), correctShortAnswer (string or null).";

        var raw = await CallGeminiAsync(prompt);
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<List<GeminiQuestionItem>>(raw, JsonOpts);
                if (parsed is { Count: > 0 })
                {
                    return parsed.Select(q => (
                        q.QuestionText,
                        Enum.TryParse<QuestionType>(q.Type, true, out var qt) ? qt : QuestionType.MultipleChoice,
                        string.IsNullOrWhiteSpace(q.Topic) ? skillName : q.Topic,
                        q.Explanation,
                        q.Options?.Select(o => (o.Text, o.IsCorrect)).ToList() ?? new List<(string, bool)>(),
                        q.CorrectShortAnswer
                    )).ToList();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse Gemini assessment questions JSON.");
            }
        }

        // Diverse fallback pool shuffled per session so repeated attempts get different questions & option order
        var pool = new List<(string QuestionText, QuestionType Type, string Topic, string Explanation, List<(string Text, bool IsCorrect)> Options, string? CorrectShortAnswer)>
        {
            ($"Which practice is most critical when scaling {skillName} workflows at the {difficulty} level?",
                QuestionType.MultipleChoice, $"{skillName} Architecture",
                $"Separation of concerns, clear interfaces, and automated checks keep {skillName} systems reliable at scale.",
                new List<(string, bool)>
                {
                    ("Modular separation of concerns and automated validation", true),
                    ("Putting all logic into a single monolithic script", false),
                    ("Disabling error handling in production", false),
                    ("Hardcoding credentials directly in source files", false)
                }, null),
            ($"In {skillName}, documenting assumptions and edge cases helps prevent silent regressions during team handoffs.",
                QuestionType.TrueFalse, $"{skillName} Best Practices",
                "Explicit edge-case documentation and automated checks make behavior predictable across teams.",
                new List<(string, bool)> { ("True", true), ("False", false) }, null),
            ($"What is the main benefit of measuring baselines before optimizing a {skillName} process?",
                QuestionType.MultipleChoice, "Performance & Metrics",
                "Measuring baselines first focuses effort on real bottlenecks instead of guesswork.",
                new List<(string, bool)>
                {
                    ("It identifies actual bottlenecks using objective data", true),
                    ("It eliminates the need for version control", false),
                    ("It intentionally doubles resource consumption", false),
                    ("It removes all validation checks", false)
                }, null),
            ($"Briefly explain why validating inputs and assumptions at boundaries is essential in {skillName}.",
                QuestionType.ShortAnswer, "Reliability & Security",
                "Boundary validation prevents malformed data, security vulnerabilities, and cascading failures.",
                new List<(string, bool)>(), "Prevents invalid data, security risks, and cascading failures"),
            ($"When troubleshooting a sudden failure in a {skillName} deliverable, what should be your first step?",
                QuestionType.MultipleChoice, "Debugging & Root Cause",
                "Reproducing the issue with logs/metrics isolates root cause before applying a fix.",
                new List<(string, bool)>
                {
                    ("Reproduce the issue and inspect logs/metrics to isolate root cause", true),
                    ("Randomly rewrite unrelated modules until it disappears", false),
                    ("Delete monitoring alerts so the error stops showing", false),
                    ("Skip testing and deploy directly to production", false)
                }, null),
            ($"Small, incremental changes with peer review reduce deployment risk in {skillName} projects.",
                QuestionType.TrueFalse, "Quality Assurance",
                "Incremental rollouts and reviews catch defects early and make rollbacks safe.",
                new List<(string, bool)> { ("True", true), ("False", false) }, null),
            ($"Which approach best ensures long-term maintainability for a {difficulty} {skillName} solution?",
                QuestionType.MultipleChoice, "Maintainability",
                "Clear naming, modular components, and regression tests lower long-term maintenance cost.",
                new List<(string, bool)>
                {
                    ("Clean modular structure paired with regression tests", true),
                    ("Duplicating logic across every file", false),
                    ("Avoiding documentation and comments completely", false),
                    ("Ignoring edge-case inputs", false)
                }, null),
            ($"In {skillName}, relying solely on manual spot-checks is sufficient for high-stakes production releases.",
                QuestionType.TrueFalse, "Testing Strategy",
                "Automated repeatable checks catch regressions far more reliably than manual checks alone.",
                new List<(string, bool)> { ("True", false), ("False", true) }, null),
            ($"What key trade-off should a {difficulty} practitioner evaluate when choosing between simplicity and complexity in {skillName}?",
                QuestionType.MultipleChoice, "Design Trade-Offs",
                "Simpler solutions are easier to debug and onboard, whereas extra complexity must justify measurable gains.",
                new List<(string, bool)>
                {
                    ("Whether added complexity delivers measurable value over a simpler design", true),
                    ("How many unused dependencies can be added", false),
                    ("Whether to disable backups", false),
                    ("How to hide error messages from logs", false)
                }, null),
            ($"Name one concrete metric you would track to verify success in a {skillName} project.",
                QuestionType.ShortAnswer, "Outcome Measurement",
                "Tracking accuracy, latency, conversion rate, error rate, or turnaround time proves real impact.",
                new List<(string, bool)>(), "Error rate, latency, accuracy, or turnaround time")
        };

        var shuffled = pool.OrderBy(_ => Random.Shared.Next()).Take(Math.Clamp(count, 1, pool.Count)).ToList();
        return shuffled.Select(q => (
            q.QuestionText,
            q.Type,
            q.Topic,
            q.Explanation,
            q.Type == QuestionType.MultipleChoice ? q.Options.OrderBy(_ => Random.Shared.Next()).ToList() : q.Options,
            q.CorrectShortAnswer
        )).ToList();
    }

    public async Task<AIWeaknessAnalysisDto> AnalyzeAssessmentPerformanceAsync(
        string skillName, double percentageScore, List<TopicPerformanceDto> topicBreakdown)
    {
        var prompt = $@"Analyze a student's {skillName} assessment result ({percentageScore:F1}%).
Topic breakdown: {JsonSerializer.Serialize(topicBreakdown)}.
Return JSON with arrays: strongTopics, weakTopics, knowledgeGaps, recommendedTopics, suggestedResources (each 2-4 concise strings).";

        var raw = await CallGeminiAsync(prompt);
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<AIWeaknessAnalysisDto>(raw, JsonOpts);
                if (parsed != null) return parsed;
            }
            catch { /* fallback below */ }
        }

        var strong = topicBreakdown.Where(t => t.Percentage >= 70).Select(t => t.Topic).ToList();
        var weak = topicBreakdown.Where(t => t.Percentage < 70).Select(t => t.Topic).ToList();

        if (strong.Count == 0) strong.Add($"{skillName} Core Concepts");
        if (weak.Count == 0 && percentageScore < 95) weak.Add($"Advanced {skillName} Edge Cases");

        return new AIWeaknessAnalysisDto(
            strong,
            weak,
            weak.Select(w => $"Deepen practical application in {w}").ToList(),
            weak.Any() ? weak : new List<string> { $"System Design with {skillName}" },
            new List<string>
            {
                $"QYNTRA Practice Lab: {skillName} Deep Dive",
                $"Official {skillName} Documentation & Patterns Guide"
            }
        );
    }

    public async Task<(bool IsCorrect, string Feedback)> EvaluateShortAnswerAsync(
        string questionText, string expectedAnswer, string userAnswer)
    {
        if (string.IsNullOrWhiteSpace(userAnswer))
            return (false, "No answer was provided.");

        var prompt = $@"Evaluate this short technical answer.
Question: {questionText}
Expected key concept: {expectedAnswer}
Student answer: {userAnswer}
Return JSON: {{ ""isCorrect"": boolean, ""feedback"": string }}";

        var raw = await CallGeminiAsync(prompt);
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                using var doc = JsonDocument.Parse(raw);
                var isCorrect = doc.RootElement.GetProperty("isCorrect").GetBoolean();
                var feedback = doc.RootElement.GetProperty("feedback").GetString() ?? "Evaluated by Gemini AI.";
                return (isCorrect, feedback);
            }
            catch { /* fallback below */ }
        }

        var expectedTokens = expectedAnswer.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 3).Distinct().ToList();
        var lowerUser = userAnswer.ToLowerInvariant();
        var matches = expectedTokens.Count(t => lowerUser.Contains(t));
        var ratio = expectedTokens.Count == 0 ? 1.0 : (double)matches / expectedTokens.Count;
        var ok = ratio >= 0.35 || lowerUser.Contains(expectedAnswer.ToLowerInvariant());

        return (ok, ok
            ? "Your answer captures the core technical concept accurately."
            : $"Partially incomplete. Key concept expected: {expectedAnswer}");
    }

    public async Task<(string Summary, int EstimatedWeeks, List<(string Title, List<string> Topics, List<string> Subtopics, double Hours, DifficultyLevel Difficulty, List<string> PracticeQuestions, List<string> Resources)> Items)> GenerateRoadmapAsync(
        string careerGoal, DifficultyLevel currentLevel, int dailyMinutes, string preference, List<string> weakTopics)
    {
        var prompt = $@"Create a personalized learning roadmap for career goal '{careerGoal}', current level '{currentLevel}', {dailyMinutes} mins/day, preference '{preference}', weak topics: {string.Join(", ", weakTopics)}.
Return JSON: {{ ""summary"": string, ""estimatedWeeks"": int, ""items"": [ {{ ""title"": string, ""topics"": string[], ""subtopics"": string[], ""hours"": number, ""difficulty"": ""Beginner""|""Intermediate""|""Advanced"", ""practiceQuestions"": string[], ""resources"": string[] }} ] }} (4 to 5 items).";

        var raw = await CallGeminiAsync(prompt);
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<GeminiRoadmapResponse>(raw, JsonOpts);
                if (parsed?.Items is { Count: > 0 })
                {
                    return (
                        parsed.Summary,
                        parsed.EstimatedWeeks > 0 ? parsed.EstimatedWeeks : 8,
                        parsed.Items.Select(i => (
                            i.Title,
                            i.Topics ?? new List<string>(),
                            i.Subtopics ?? new List<string>(),
                            i.Hours > 0 ? i.Hours : 8,
                            Enum.TryParse<DifficultyLevel>(i.Difficulty, true, out var d) ? d : currentLevel,
                            i.PracticeQuestions ?? new List<string>(),
                            i.Resources ?? new List<string>()
                        )).ToList()
                    );
                }
            }
            catch { /* fallback below */ }
        }

        var weeks = dailyMinutes >= 90 ? 6 : 10;
        var summary = $"Personalized {weeks}-week {careerGoal} roadmap tailored for {currentLevel} level ({dailyMinutes} min/day, {preference}).";
        var goal = careerGoal.ToLowerInvariant();

        List<(string Title, List<string> Topics, List<string> Subtopics, double Hours, DifficultyLevel Difficulty, List<string> PracticeQuestions, List<string> Resources)> items;

        if (goal.Contains("data analyst"))
        {
            items = new()
            {
                ("Excel, Data Cleaning & Business Statistics",
                    new() { "Advanced Excel", "Data Cleaning", "Descriptive Statistics" },
                    new() { "XLOOKUP & Pivot Tables", "Handling Missing/Duplicate Data", "Mean, Median, Variance & Correlation" },
                    10, DifficultyLevel.Beginner,
                    new() { "Clean a messy sales CSV and build a KPI summary sheet" },
                    new() { "Microsoft Excel Analytics Guide", "QYNTRA Statistics Lab" }),
                ("SQL & Relational Data Querying",
                    new() { "SQL Joins & Aggregations", "CTEs & Window Functions", "Query Optimization" },
                    new() { "INNER vs LEFT JOIN", "ROW_NUMBER, RANK, LAG/LEAD", "GROUP BY & HAVING" },
                    14, DifficultyLevel.Intermediate,
                    new() { "Write a SQL query to find top 3 customers per region by revenue" },
                    new() { "QYNTRA SQL Server Course", "Mode SQL Tutorial" }),
                ("Python for Data Analysis (Pandas & NumPy)",
                    new() { "NumPy Arrays", "Pandas DataFrames", "Exploratory Data Analysis" },
                    new() { "GroupBy & Merging", "Outlier Detection", "Matplotlib / Seaborn Plots" },
                    12, DifficultyLevel.Intermediate,
                    new() { "Analyze churn dataset and plot cohort retention" },
                    new() { "Pandas Official Docs", "QYNTRA Python Assessment" }),
                ("BI Dashboards & Data Storytelling",
                    new() { "Power BI & DAX", "Tableau", "Executive Storytelling" },
                    new() { "Star Schema Modeling", "Calculated Measures (DAX)", "KPI Cards & Drill-throughs" },
                    12, DifficultyLevel.Intermediate,
                    new() { "Build an interactive Sales & Margin dashboard in Power BI" },
                    new() { "Microsoft Learn: Power BI", "Storytelling with Data" })
            };
        }
        else if (goal.Contains("python"))
        {
            items = new()
            {
                ("Python Core, OOP & Pythonic Idioms",
                    new() { "Data Types & Comprehensions", "Decorators & Generators", "OOP & Typing" },
                    new() { "List/Dict Comprehensions", "yield & Lazy Iterators", "Type Hints & Dataclasses" },
                    10, DifficultyLevel.Beginner,
                    new() { "Build a custom retry decorator and lazy log file generator" },
                    new() { "Python 3 Official Docs", "QYNTRA Python Assessment" }),
                ("Data Structures, Algorithms & Pytest",
                    new() { "Hash Maps & Trees", "Sliding Window & Binary Search", "Unit Testing" },
                    new() { "Time/Space Complexity", "pytest Fixtures & Mocking", "Recursion & DP" },
                    12, DifficultyLevel.Intermediate,
                    new() { "Solve Two Sum, Valid Parentheses, and Maximum Subarray in Python" },
                    new() { "QYNTRA Coding Arena (Python)" }),
                ("Backend APIs with FastAPI & Django",
                    new() { "FastAPI / Django REST", "Pydantic Validation", "JWT Authentication" },
                    new() { "Async Endpoints", "Dependency Injection", "OpenAPI Docs" },
                    14, DifficultyLevel.Intermediate,
                    new() { "Build a JWT-authenticated REST API with Pydantic schemas" },
                    new() { "FastAPI Official Documentation" }),
                ("Databases, Docker & Production Deployment",
                    new() { "PostgreSQL & SQLAlchemy", "Redis Caching", "Docker & CI/CD" },
                    new() { "Alembic Migrations", "Connection Pooling", "Multi-stage Dockerfiles" },
                    10, DifficultyLevel.Advanced,
                    new() { "Containerize a FastAPI + PostgreSQL service with Docker Compose" },
                    new() { "QYNTRA PostgreSQL & GitHub Assessments" })
            };
        }
        else if (goal.Contains("ai") || goal.Contains("machine learning"))
        {
            items = new()
            {
                ("Python, Linear Algebra & Probability",
                    new() { "NumPy & Pandas", "Vectors & Matrices", "Probability & Distributions" },
                    new() { "Dot Products & Norms", "Bayes Theorem", "Train/Val/Test Splits" },
                    10, DifficultyLevel.Beginner,
                    new() { "Implement cosine similarity from scratch using NumPy" },
                    new() { "3Blue1Brown Linear Algebra", "QYNTRA Python Assessment" }),
                ("Classical Machine Learning (Scikit-learn)",
                    new() { "Supervised Learning", "Feature Engineering", "Model Evaluation" },
                    new() { "Linear/Logistic Regression", "Random Forests & XGBoost", "Precision, Recall, ROC-AUC" },
                    14, DifficultyLevel.Intermediate,
                    new() { "Train and tune a classification pipeline with cross-validation" },
                    new() { "Scikit-learn User Guide" }),
                ("Deep Learning & Transformers (PyTorch)",
                    new() { "Neural Networks", "Backpropagation", "Transformer Architecture" },
                    new() { "Loss Functions & Optimizers", "Self-Attention Mechanism", "Fine-Tuning" },
                    14, DifficultyLevel.Intermediate,
                    new() { "Build and train a PyTorch classifier with validation tracking" },
                    new() { "PyTorch Tutorials" }),
                ("Generative AI, LLMs, RAG & AI Agents",
                    new() { "Prompt Engineering", "RAG & Vector Databases", "Agentic Tool Calling" },
                    new() { "Embeddings & Chunking", "Structured JSON Outputs", "Hallucination Evals" },
                    14, DifficultyLevel.Advanced,
                    new() { "Build a RAG Q&A assistant using Gemini API and vector search" },
                    new() { "Google Gemini API Docs", "QYNTRA AI Interview Simulator" })
            };
        }
        else if (goal.Contains("frontend") || goal.Contains("react"))
        {
            items = new()
            {
                ("Semantic HTML5, Modern CSS & Tailwind",
                    new() { "Semantic HTML & Accessibility", "Flexbox & CSS Grid", "Tailwind CSS" },
                    new() { "ARIA Roles", "Responsive Breakpoints", "Design Tokens & Dark Mode" },
                    10, DifficultyLevel.Beginner,
                    new() { "Build a responsive SaaS landing page with accessible navigation" },
                    new() { "MDN Web Docs", "QYNTRA HTML/CSS Assessments" }),
                ("JavaScript (ES2024+) & TypeScript",
                    new() { "Event Loop & Closures", "Async/Await & Fetch", "TypeScript Generics" },
                    new() { "Microtasks vs Macrotasks", "Type Narrowing", "Utility Types" },
                    12, DifficultyLevel.Intermediate,
                    new() { "Implement a typed API client with retry and token refresh" },
                    new() { "QYNTRA JavaScript & TypeScript Assessments" }),
                ("React.js Architecture & Hooks",
                    new() { "Hooks & Custom Hooks", "State Architecture", "Reconciliation & Memoization" },
                    new() { "useRef vs useState", "React Hook Form + Zod", "Error Boundaries" },
                    14, DifficultyLevel.Intermediate,
                    new() { "Build a multi-step validated form with live preview" },
                    new() { "React Official Docs", "QYNTRA React Assessment" }),
                ("Next.js App Router, Performance & Testing",
                    new() { "Server & Client Components", "Core Web Vitals", "E2E Testing" },
                    new() { "App Router Layouts", "Code Splitting", "Playwright / Jest" },
                    12, DifficultyLevel.Advanced,
                    new() { "Optimize LCP/CLS and write E2E tests for core flows" },
                    new() { "Next.js App Router Mastery Course" })
            };
        }
        else if (goal.Contains("java"))
        {
            items = new()
            {
                ("Core Java, JVM & Collections",
                    new() { "OOP & Interfaces", "Collections Framework", "JVM Memory Model" },
                    new() { "HashMap Internals", "Generics & Streams", "Exception Handling" },
                    10, DifficultyLevel.Beginner,
                    new() { "Implement an LRU Cache using LinkedHashMap" },
                    new() { "QYNTRA Java Assessment" }),
                ("Concurrency, DSA & JUnit Testing",
                    new() { "Multithreading & Executors", "Data Structures & Algorithms", "JUnit 5 & Mockito" },
                    new() { "CompletableFuture", "Trees & Graphs", "Unit & Integration Tests" },
                    12, DifficultyLevel.Intermediate,
                    new() { "Solve core DSA problems and write parameterized JUnit tests" },
                    new() { "QYNTRA DSA Assessment" }),
                ("Spring Boot, REST APIs & Security",
                    new() { "Spring Boot & DI", "Spring Data JPA", "Spring Security & JWT" },
                    new() { "ControllerAdvice", "Transactions & Pagination", "Role-Based Auth" },
                    14, DifficultyLevel.Intermediate,
                    new() { "Build a Spring Boot CRUD service with JWT authentication" },
                    new() { "Spring Boot Reference Docs" }),
                ("SQL Databases, Docker & Microservices",
                    new() { "PostgreSQL / MySQL", "Docker & CI/CD", "System Design" },
                    new() { "Indexing & Query Tuning", "Caching with Redis", "API Gateway" },
                    12, DifficultyLevel.Advanced,
                    new() { "Deploy a containerized Spring Boot + MySQL app" },
                    new() { "QYNTRA MySQL & System Design" })
            };
        }
        else if (goal.Contains("backend"))
        {
            items = new()
            {
                ("Language Mastery & Clean Architecture",
                    new() { "Clean Architecture", "Dependency Injection", "Async Programming" },
                    new() { "Domain/Application Layers", "SOLID Principles", "Structured Logging" },
                    10, DifficultyLevel.Beginner,
                    new() { "Refactor a monolithic controller into Service + Repository layers" },
                    new() { "QYNTRA Backend Assessments" }),
                ("RESTful APIs, Validation & Auth",
                    new() { "HTTP Semantics & Status Codes", "DTO Validation", "JWT & Rate Limiting" },
                    new() { "Refresh Token Rotation", "RBAC Policies", "OpenAPI/Swagger" },
                    14, DifficultyLevel.Intermediate,
                    new() { "Build a secure auth + CRUD API with rate limiting" },
                    new() { "ASP.NET Core 10 Clean Architecture Course" }),
                ("Databases, Indexing & Caching",
                    new() { "SQL Server / PostgreSQL", "Indexing & Execution Plans", "Redis Caching" },
                    new() { "Clustered vs Non-Clustered", "ACID Transactions", "Cache Invalidation" },
                    12, DifficultyLevel.Intermediate,
                    new() { "Optimize slow SQL queries using composite indexes" },
                    new() { "SQL Server Performance Tuning Course" }),
                ("Distributed Systems, Docker & CI/CD",
                    new() { "Message Queues", "Docker Containers", "Observability" },
                    new() { "Idempotency", "Health Checks", "Automated CI/CD" },
                    12, DifficultyLevel.Advanced,
                    new() { "Design a fault-tolerant background job pipeline" },
                    new() { "QYNTRA System Design Interview" })
            };
        }
        else
        {
            // ASP.NET Full Stack Developer (and custom full-stack roles)
            items = new()
            {
                ("C# 13, LINQ & Async Programming",
                    new() { "C# Type System", "LINQ & Deferred Execution", "Async/Await" },
                    new() { "Value vs Reference Types", "IEnumerable vs IQueryable", "Task & CancellationTokens" },
                    10, DifficultyLevel.Beginner,
                    new() { "Write an async service using CancellationToken and LINQ" },
                    new() { "QYNTRA C# Assessment" }),
                ("ASP.NET Core Web API, EF Core & SQL Server",
                    new() { "REST Controllers & Middleware", "EF Core Migrations", "SQL Server Indexing" },
                    new() { "AsNoTracking", "Fluent API Relationships", "Global Exception Handling" },
                    14, DifficultyLevel.Intermediate,
                    new() { "Build a normalized SQL Server schema with EF Core migrations" },
                    new() { "ASP.NET Core 10 Clean Architecture Course" }),
                ("JWT Authentication & Role Authorization",
                    new() { "ASP.NET Identity", "JWT + Refresh Tokens", "RBAC & CORS" },
                    new() { "Password Hashing", "Token Rotation", "Rate Limiting" },
                    10, DifficultyLevel.Intermediate,
                    new() { "Implement Student/Instructor/Admin role policies" },
                    new() { "QYNTRA ASP.NET Core Assessment" }),
                ("Next.js, React & TypeScript Frontend",
                    new() { "App Router & Hooks", "React Hook Form + Zod", "Tailwind & Recharts" },
                    new() { "API Client with Token Refresh", "Responsive Dashboards", "Dark/Light Theme" },
                    12, DifficultyLevel.Intermediate,
                    new() { "Connect a Next.js dashboard to ASP.NET Core Web API" },
                    new() { "Next.js App Router Mastery Course" })
            };
        }

        if (weakTopics.Count > 0)
        {
            items.Add((
                "Personalized Weakness Remediation (From Your Assessments)",
                weakTopics.Take(4).ToList(),
                new() { "Targeted Concept Review", "Timed Practice Drills", "Mock Interview Check" },
                6,
                currentLevel,
                new() { $"Score 80%+ on a follow-up assessment in {weakTopics.First()}" },
                new() { "QYNTRA AI Skill Assessments", "QYNTRA AI Interview Simulator" }
            ));
        }

        return (summary, weeks, items);
    }

    public async Task<List<(string QuestionText, string ExpectedKeyPoints, string TopicTag)>> GenerateInterviewQuestionsAsync(
        string category, string jobRole, string difficulty, string interviewType, string experienceLevel,
        int count, string? specificSkills = null, string? jobDescription = null, string? companyType = null, string? resumeText = null)
    {
        var roleLabel = string.IsNullOrWhiteSpace(jobRole) ? category : jobRole;
        var hasResume = !string.IsNullOrWhiteSpace(resumeText);
        var hasJd = !string.IsNullOrWhiteSpace(jobDescription);
        var resumeSnippet = hasResume ? resumeText!.Trim()[..Math.Min(resumeText.Trim().Length, 2400)] : "";
        var jdSnippet = hasJd ? jobDescription!.Trim()[..Math.Min(jobDescription.Trim().Length, 2000)] : "";

        var prompt = $@"You are an experienced, warm Indian corporate interviewer (Arjun Kapoor) conducting a live video-call interview for '{roleLabel}' (Category: '{category}').
Configuration:
- Difficulty: {difficulty}
- Interview Type: {interviewType}
- Experience Level: {experienceLevel}
- Company Type: {companyType ?? "Modern Tech / Enterprise"}
- Focus Skills: {specificSkills ?? "Role core competencies"}
{(hasJd ? $"Job Description:\n{jdSnippet}\n" : "")}
{(hasResume ? $"Candidate Resume:\n{resumeSnippet}\n" : "")}

Generate exactly {count} realistic, natural, conversational, role-accurate interview questions progressing like a real human interviewer:
- Question 1 (TopicTag: 'Introduction'): Warmly welcome the candidate, mention their role ({roleLabel}){(hasResume ? " and resume" : "")}, and ask them to introduce themselves, their key skills/projects, and career goal.
- Next ~35% of questions (TopicTag prefix 'Basic · '): Clear foundational / conceptual questions every {roleLabel} should know.
- Middle ~35% of questions (TopicTag prefix 'Intermediate · '): Practical, hands-on, debugging, or real workflow questions relevant to '{roleLabel}'{(hasJd ? " and the JD" : "")}{(hasResume ? " and the resume" : "")}.
- Final ~30% of questions (TopicTag prefix 'Hard · '): Challenging scenario-based, trade-off, scalability, or leadership/architecture questions.
Never write robotic template sentences. Ask short, direct, realistic human questions.
Variation nonce: {Guid.NewGuid():N}
Return JSON array of {{ ""questionText"": string, ""expectedKeyPoints"": string, ""topicTag"": string }}.";

        var raw = await CallGeminiAsync(prompt);
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<List<GeminiInterviewQuestion>>(raw, JsonOpts);
                if (parsed is { Count: > 0 })
                    return parsed.Select(q => (q.QuestionText, q.ExpectedKeyPoints, string.IsNullOrWhiteSpace(q.TopicTag) ? roleLabel : q.TopicTag)).ToList();
            }
            catch { /* fallback below */ }
        }

        return BuildProgressiveHumanQuestions(category, roleLabel, difficulty, interviewType, experienceLevel, count, specificSkills, jdSnippet, resumeSnippet);
    }

    private static List<(string QuestionText, string ExpectedKeyPoints, string TopicTag)> BuildProgressiveHumanQuestions(
        string category, string roleLabel, string difficulty, string interviewType, string experienceLevel,
        int count, string? specificSkills, string jdSnippet, string resumeSnippet)
    {
        var hasResume = !string.IsNullOrWhiteSpace(resumeSnippet);
        var hasJd = !string.IsNullOrWhiteSpace(jdSnippet);
        var ctx = $"{category} {roleLabel} {specificSkills}".ToLowerInvariant();

        var intro = (
            hasResume
                ? $"Hello and welcome! I've gone through your resume for the {roleLabel} position. Let's start with a quick introduction—tell me about yourself, the key projects or work you've done, and why you're excited about this role."
                : $"Hello and welcome! Good to meet you today. Let's begin with your introduction—could you tell me about your background, your strongest skills for the {roleLabel} role, and what you're looking to build next?",
            "Clear self-introduction, background/education, relevant skills or projects with outcomes, and motivation for the role.",
            "Introduction"
        );

        var basic = new List<(string Q, string Key, string Tag)>();
        var intermediate = new List<(string Q, string Key, string Tag)>();
        var hard = new List<(string Q, string Key, string Tag)>();

        if (ctx.Contains("data analyst") || ctx.Contains("business analyst") || ctx.Contains("power bi") || ctx.Contains("tableau") || ctx.Contains("excel") || ctx.Contains("analytics"))
        {
            basic.AddRange(new[]
            {
                ("What is the difference between INNER JOIN and LEFT JOIN in SQL? Can you give a quick example?", "INNER JOIN returns only matching rows; LEFT JOIN returns all left rows plus NULLs for unmatched right rows; clear example.", "Basic · SQL"),
                ("In Excel or Power BI, how do you handle missing values and duplicate rows before building a report?", "Profiling data, removing duplicates carefully, imputing/flagging NULLs, validating row counts.", "Basic · Data Cleaning"),
                ("Explain the difference between a primary key, a foreign key, and a unique constraint.", "Uniqueness, NULL rules, referential integrity, and table relationships.", "Basic · Databases"),
                ("When would you choose a bar chart, a line chart, or a scatter plot for a business dashboard?", "Comparison (bar), trends over time (line), correlation between two variables (scatter).", "Basic · Visualization"),
            });
            intermediate.AddRange(new[]
            {
                ("Suppose you need to delete duplicate customer records in SQL Server but keep only the latest entry. How would you write that query?", "Using ROW_NUMBER() OVER (PARTITION BY ... ORDER BY date DESC) inside a CTE and deleting row_num > 1.", "Intermediate · SQL"),
                ("How is a Measure different from a Calculated Column in Power BI (DAX), and which one is better for performance?", "Measures calculate dynamically in filter context using less memory; calculated columns evaluate row-by-row and increase model size.", "Intermediate · Power BI"),
                ("A marketing manager asks why monthly revenue went up while profit margin went down. How would you analyze it?", "Breaking down discounts, COGS, product mix, channel costs, and cohort comparison.", "Intermediate · Analysis"),
                ("How do you validate that the numbers on your dashboard actually match the source database?", "Reconciliation totals, sample spot-checks, date-range alignment, automated refresh checks.", "Intermediate · Quality"),
            });
            hard.AddRange(new[]
            {
                ("Sales suddenly dropped 15% in one region last week. Walk me step by step through how you'd investigate and present your findings to leadership.", "Data sanity check first, funnel/SKU/channel segmentation, external factors, root cause, revenue impact, recommended actions.", "Hard · Case Study"),
                ("Your Power BI report with 50 million rows takes 25 seconds to load. How would you optimize it end to end?", "Star schema, removing unused columns, query folding, incremental refresh, aggregation tables, DAX optimization.", "Hard · Performance"),
                ("If two departments define 'Active Customer' differently and ask you for one executive report, how do you resolve it?", "Aligning business stakeholders, documenting one metric dictionary, governance, and transparent notes.", "Hard · Strategy"),
            });
        }
        else if (ctx.Contains("ai ") || ctx.Contains("machine learning") || ctx.Contains("generative") || ctx.Contains("llm") || ctx.Contains("data scien") || ctx.Contains("nlp") || ctx.Contains("prompt"))
        {
            basic.AddRange(new[]
            {
                ("In simple terms, what is overfitting in machine learning and how can you detect it?", "Model memorizes training data; high train accuracy but poor validation accuracy; fix with regularization, more data, cross-validation.", "Basic · ML Fundamentals"),
                ("Explain the difference between supervised, unsupervised, and reinforcement learning with one real-world example each.", "Labeled prediction (spam/price), unlabeled grouping (clustering), reward-based learning (games/robotics).", "Basic · ML Types"),
                ("Why do we split data into training, validation, and test sets instead of evaluating on training data?", "Preventing data leakage, tuning hyperparameters on validation, unbiased final estimate on test set.", "Basic · Evaluation"),
                ("What is the difference between a classification problem and a regression problem?", "Discrete class labels vs continuous numerical values, with example metrics like accuracy/F1 vs RMSE/MAE.", "Basic · Concepts"),
            });
            intermediate.AddRange(new[]
            {
                ("Explain how Retrieval-Augmented Generation (RAG) works and why companies prefer it over fine-tuning alone.", "Chunking, embeddings, vector search, prompt grounding, up-to-date facts, lower cost, citations.", "Intermediate · GenAI & RAG"),
                ("When a dataset is heavily imbalanced (for example, 98% normal and 2% fraud), why is accuracy misleading and what metrics should you use?", "Predicting all majority gets 98%; use Precision, Recall, F1-score, PR-AUC, class weighting or resampling.", "Intermediate · Metrics"),
                ("How do you design a strong prompt to make an LLM return reliable, structured JSON without extra text?", "Clear role/task, strict schema, few-shot examples, low temperature, validation and retry handling.", "Intermediate · Prompting"),
                ("What steps do you take to handle missing features, outliers, and categorical variables in a ML pipeline?", "Imputation, outlier checks, one-hot/target encoding, fitting preprocessors only on train set.", "Intermediate · Pipelines"),
            });
            hard.AddRange(new[]
            {
                ("Your RAG chatbot occasionally hallucinates wrong answers for internal policies. How would you diagnose and reduce hallucinations in production?", "Evaluating retrieval vs generation separately, hybrid search + reranking, stricter grounding prompts, citations, abstain fallback.", "Hard · Architecture"),
                ("How would you monitor an AI or ML model after deploying it to production, and when would you retrain it?", "Latency/cost/error tracking, data drift & concept drift, feedback loop, shadow testing, scheduled or trigger-based retraining.", "Hard · MLOps"),
                ("How do you balance model accuracy, inference latency, and API cost when serving an LLM app to 100,000 users?", "Model routing (small vs large), caching, streaming, batching, token pruning, fallback thresholds.", "Hard · System Design"),
            });
        }
        else if (ctx.Contains("hr") || ctx.Contains("recruit") || ctx.Contains("talent") || ctx.Contains("management") || ctx.Contains("product manager") || ctx.Contains("project manager"))
        {
            basic.AddRange(new[]
            {
                ("What are the key stages of an end-to-end recruitment or hiring lifecycle?", "Requirement gathering, sourcing, screening, structured interviews, offer, negotiation, onboarding.", "Basic · Process"),
                ("What is the difference between a job description and a job specification?", "Duties/responsibilities of the role vs skills, qualifications, and experience required from the candidate.", "Basic · Fundamentals"),
                ("How do you evaluate whether a candidate is a strong culture fit—not just technically qualified?", "Structured behavioral questions (STAR), values alignment, teamwork, adaptability, avoiding personal bias.", "Basic · Screening"),
                ("Which 3 HR or team metrics matter most to track hiring and retention health?", "Time to hire, cost per hire, offer acceptance rate, attrition/turnover rate, eNPS.", "Basic · Metrics"),
            });
            intermediate.AddRange(new[]
            {
                ("Two key team members are in constant conflict and it's delaying a project. How would you resolve it fairly?", "Private listening, separating facts from emotions, aligning on shared goal, clear action items, follow-up.", "Intermediate · Conflict"),
                ("You have 10 urgent open roles and limited budget. How do you prioritize sourcing and close the most critical roles first?", "Business impact, bottleneck roles, internal referrals, pipeline conversion metrics, hiring-manager alignment.", "Intermediate · Prioritization"),
                ("How do you design an onboarding process so a new hire becomes productive in their first 30–60–90 days?", "Pre-boarding, buddy assignment, clear 30/60/90 milestones, regular check-ins, early feedback.", "Intermediate · Onboarding"),
            });
            hard.AddRange(new[]
            {
                ("A top performer asks for an immediate 35% salary hike outside the appraisal cycle, saying they have another offer. How do you handle it?", "Stay calm, check market benchmarks & internal parity, understand career motivations, explore total rewards & retention plan.", "Hard · Scenario"),
                ("Employee attrition jumped from 10% to 24% in six months. Walk me through your diagnostic and turnaround plan.", "Exit interview trends, pulse surveys, manager/team heatmaps, compensation review, targeted action plan & tracking.", "Hard · Strategy"),
                ("How would you handle an ethical or policy violation reported anonymously against a senior manager?", "Confidentiality, neutral fact-based investigation, legal/compliance escalation, fair documentation, zero retaliation.", "Hard · Ethics"),
            });
        }
        else if (ctx.Contains("market") || ctx.Contains("seo") || ctx.Contains("sales") || ctx.Contains("social media") || ctx.Contains("content") || ctx.Contains("growth"))
        {
            basic.AddRange(new[]
            {
                ("What is the difference between SEO and paid search (SEM), and when would you use each?", "Organic long-term compounding traffic vs immediate paid intent-based traffic; combining both for funnel coverage.", "Basic · Channels"),
                ("Explain CTR, Conversion Rate, and CAC in simple business terms.", "Clicks/Impressions (CTR), Conversions/Clicks (CVR), Total Acquisition Spend/New Customers (CAC).", "Basic · Metrics"),
                ("What makes a landing page actually convert visitors into leads or customers?", "Clear value proposition, strong headline, social proof, mobile speed, single focused CTA, low friction form.", "Basic · Conversion"),
                ("How do you identify your ideal target audience before launching a campaign?", "Demographics, pain points, search intent, past buyer data, customer interviews, personas.", "Basic · Strategy"),
            });
            intermediate.AddRange(new[]
            {
                ("Your ad campaign has a great CTR (5%), but almost no one is signing up. Where is the problem and how do you fix it?", "Message mismatch, slow landing page, weak trust/offer, confusing CTA, long form—run A/B tests.", "Intermediate · Funnel"),
                ("How do you structure an A/B test so the results are actually trustworthy?", "One variable at a time, clear hypothesis, sufficient sample size, consistent duration, statistical confidence.", "Intermediate · Testing"),
                ("A potential client says 'Your product is too expensive' during a sales call. How do you respond?", "Acknowledge, uncover true objection, reframe value/ROI vs cost of inaction, offer scoped option if appropriate.", "Intermediate · Sales"),
            });
            hard.AddRange(new[]
            {
                ("You have a ₹1,00,000 monthly budget to launch a brand-new product with zero brand awareness. How would you allocate it?", "Testing phase across channels, high-intent capture + content + retargeting, KPI milestones, kill losers/scale winners.", "Hard · Growth Plan"),
                ("How would you handle attribution when a user sees an Instagram reel, reads a blog post, and finally converts via Google search?", "Moving beyond last-click to multi-touch/UTM tracking, cohort lift tests, and blended CAC/MER review.", "Hard · Attribution"),
            });
        }
        else if (ctx.Contains("financ") || ctx.Contains("account") || ctx.Contains("bank") || ctx.Contains("audit") || ctx.Contains("tax") || ctx.Contains("invest"))
        {
            basic.AddRange(new[]
            {
                ("What are the three core financial statements and how are they connected?", "Income Statement (P&L), Balance Sheet, Cash Flow Statement—net income flows to retained earnings and operating cash flow.", "Basic · Statements"),
                ("What is the difference between revenue, gross profit, and net profit?", "Top-line sales vs after COGS vs after all operating expenses, interest, and taxes.", "Basic · Fundamentals"),
                ("Explain the difference between accounts receivable and accounts payable.", "Money owed to the company by customers (asset) vs money the company owes suppliers (liability).", "Basic · Working Capital"),
                ("What is depreciation, and is it a cash expense?", "Allocating asset cost over useful life; non-cash expense that reduces taxable income and is added back in cash flow.", "Basic · Accounting"),
            });
            intermediate.AddRange(new[]
            {
                ("A company shows strong profit on its P&L, yet has negative operating cash flow. What could be happening?", "Rising receivables, inventory buildup, unpaid credit sales, aggressive revenue recognition, working capital strain.", "Intermediate · Analysis"),
                ("How do you perform a monthly budget-vs-actual variance analysis for leadership?", "Price vs volume vs timing variances, material threshold focus, root-cause commentary, updated forecast.", "Intermediate · FP&A"),
                ("Which ratios would you check first to evaluate a company's short-term liquidity and debt health?", "Current ratio, quick ratio, debt-to-equity, interest coverage ratio, cash conversion cycle.", "Intermediate · Ratios"),
            });
            hard.AddRange(new[]
            {
                ("If you had to value a profitable mid-size business in 20 minutes, which methods would you combine and why?", "DCF (intrinsic value), comparable company multiples (EV/EBITDA, P/E), and sensitivity ranges.", "Hard · Valuation"),
                ("You spot a recurring reconciliation discrepancy right before quarterly audit close. What steps do you take?", "Isolate the period/entry, trace source vouchers, assess materiality, escalate transparently, document controls fix.", "Hard · Controls"),
            });
        }
        else if (ctx.Contains("ui") || ctx.Contains("ux") || ctx.Contains("design") || ctx.Contains("figma") || ctx.Contains("graphic"))
        {
            basic.AddRange(new[]
            {
                ("What is the difference between UI design and UX design?", "UX focuses on research, flows, and usability; UI focuses on visual craft, typography, color, and interaction polish.", "Basic · Fundamentals"),
                ("When would you use low-fidelity wireframes instead of a high-fidelity Figma prototype?", "Fast exploration and flow validation before spending time on visual polish and stakeholders nitpicking colors.", "Basic · Process"),
                ("Name 3 accessibility best practices every designer should follow.", "Color contrast (WCAG), readable font sizes, keyboard focus states, clear labels/alt text, touch targets.", "Basic · Accessibility"),
            });
            intermediate.AddRange(new[]
            {
                ("Users drop off during a 4-step signup form. How would you diagnose and redesign it?", "Analytics funnel drop-off, session recordings/interviews, cut unnecessary fields, progressive disclosure, inline validation.", "Intermediate · UX Problem"),
                ("How do you build and maintain a scalable design system for multiple product teams?", "Design tokens, reusable component variants, clear documentation, engineering sync, versioning.", "Intermediate · Systems"),
            });
            hard.AddRange(new[]
            {
                ("A stakeholder insists on adding a flashy popup that you know hurts user experience. How do you handle it?", "Share user evidence/risks, propose a non-intrusive alternative, align on measurable success metric, run an A/B test.", "Hard · Stakeholder"),
            });
        }
        else if (ctx.Contains("cloud") || ctx.Contains("devops") || ctx.Contains("aws") || ctx.Contains("azure") || ctx.Contains("docker") || ctx.Contains("kubernetes") || ctx.Contains("cyber") || ctx.Contains("security"))
        {
            basic.AddRange(new[]
            {
                ("What is the difference between a Virtual Machine and a Docker Container?", "VMs virtualize hardware with a full guest OS; containers share the host kernel and are lighter and faster to start.", "Basic · Containers"),
                ("Explain CI/CD in simple terms and why engineering teams rely on it.", "Automated build/test (CI) and safe repeatable deployment (CD) to catch bugs early and ship faster.", "Basic · DevOps"),
                ("What is the difference between authentication and authorization?", "AuthN verifies who you are (login/JWT); AuthZ verifies what resources/actions you are allowed to access (roles/claims).", "Basic · Security"),
            });
            intermediate.AddRange(new[]
            {
                ("How do you keep secrets, API keys, and database passwords safe across dev, staging, and production?", "Secret managers/Key Vault, env variables, least privilege, never committing to Git, key rotation.", "Intermediate · Security"),
                ("What happens step by step when a user visits an HTTPS website behind a load balancer?", "DNS resolution, TCP/TLS handshake, load balancer health check & routing, app response, caching/CDN.", "Intermediate · Networking"),
                ("Explain the top common web vulnerabilities (like SQL Injection and XSS) and how you prevent them.", "Parameterized queries/ORMs for SQLi; output encoding, sanitization, and CSP headers for XSS.", "Intermediate · OWASP"),
            });
            hard.AddRange(new[]
            {
                ("A production deployment suddenly causes 500 errors for 30% of users. Walk me through your incident response.", "Detect/confirm blast radius, immediate rollback or feature-flag kill switch, gather logs/traces, root cause fix, blameless postmortem.", "Hard · Incident"),
                ("How would you design a zero-downtime deployment pipeline for a busy API with database schema changes?", "Blue-green/canary rollout, backward-compatible expand-and-contract migrations, health probes, automated rollback.", "Hard · Architecture"),
            });
        }
        else
        {
            // Default: Web / Software / Full Stack Developer (and general technical roles)
            basic.AddRange(new[]
            {
                ("What is the difference between synchronous and asynchronous programming, and where do you use async/await?", "Blocking vs non-blocking I/O; keeping UI/server threads responsive during API or database calls.", "Basic · Fundamentals"),
                ("Explain the difference between HTTP GET, POST, PUT, PATCH, and DELETE with appropriate status codes.", "Idempotency, reading vs creating vs full/partial update vs delete; 200, 201, 204, 400, 401, 403, 404, 500.", "Basic · REST APIs"),
                ("What is the difference between SQL INNER JOIN and LEFT JOIN, and why do indexes speed up queries?", "Matching vs preserving left rows; B-tree indexes reduce full table scans at the cost of extra write overhead.", "Basic · Databases"),
                ("In frontend development (React/Next.js or JS), what is the difference between state and props?", "Props are read-only inputs passed from parent; state is mutable local data that triggers UI re-renders.", "Basic · Frontend"),
            });
            intermediate.AddRange(new[]
            {
                ("How does JWT authentication work with Access Tokens and Refresh Tokens, and where should tokens be stored safely?", "Signed stateless short-lived access token, rotated refresh token in DB, HttpOnly/Secure cookies or careful handling, expiry.", "Intermediate · Security"),
                ("Walk me through how you debug a slow API endpoint that suddenly takes 4 seconds instead of 150ms.", "Check logs/traces, isolate DB query (EXPLAIN/execution plan) vs N+1 queries vs external calls vs CPU/memory, add caching/indexes.", "Intermediate · Debugging"),
                ("What are the key differences between client-side rendering (CSR) and server-side rendering (SSR)?", "Initial HTML load speed, SEO, TTFB, hydration cost, server compute vs browser compute.", "Intermediate · Architecture"),
                ("Tell me about a real bug or feature in one of your projects that gave you trouble—how did you solve it?", "Clear problem context, structured root-cause investigation, exact fix, and what you learned.", "Intermediate · Project"),
            });
            hard.AddRange(new[]
            {
                ("How would you design a rate limiter and caching strategy to protect a public API from sudden traffic spikes?", "Token bucket or sliding window in Redis, graceful 429 headers, CDN/cache headers, cache invalidation strategy.", "Hard · System Design"),
                ("Suppose two users try to book the exact last seat at the exact same millisecond. How do you prevent double booking?", "Database transactions with row-level locking, optimistic concurrency (rowversion), or unique constraints + idempotency keys.", "Hard · Concurrency"),
                ("How would you scale a single-server web app to support 10x more traffic without rewriting everything?", "Measure bottlenecks first, horizontal stateless scaling behind load balancer, read replicas, caching, async queues, CDN.", "Hard · Scalability"),
            });
        }

        // Shuffle WITHIN each tier so questions never repeat, while keeping progression strictly Basic -> Intermediate -> Hard
        var shuffledBasic = basic.OrderBy(_ => Random.Shared.Next()).ToList();
        var shuffledInter = intermediate.OrderBy(_ => Random.Shared.Next()).ToList();
        var shuffledHard = hard.OrderBy(_ => Random.Shared.Next()).ToList();

        var remaining = Math.Max(1, count - 1);
        var basicTarget = Math.Max(1, (int)Math.Ceiling(remaining * 0.35));
        var hardTarget = remaining >= 4 ? Math.Max(1, (int)Math.Floor(remaining * 0.30)) : (remaining >= 3 ? 1 : 0);
        var interTarget = Math.Max(0, remaining - basicTarget - hardTarget);

        var result = new List<(string QuestionText, string ExpectedKeyPoints, string TopicTag)> { intro };

        result.AddRange(shuffledBasic.Take(basicTarget));
        result.AddRange(shuffledInter.Take(interTarget));
        result.AddRange(shuffledHard.Take(hardTarget));

        // Top up from remaining pools in order if count exceeded one tier's size
        var leftovers = shuffledBasic.Skip(basicTarget)
            .Concat(shuffledInter.Skip(interTarget))
            .Concat(shuffledHard.Skip(hardTarget))
            .ToList();

        var idx = 0;
        while (result.Count < count && idx < leftovers.Count)
        {
            result.Add(leftovers[idx++]);
        }

        return result.Take(count).ToList();
    }

    public async Task<InterviewAnswerDto> EvaluateInterviewAnswerAsync(
        string category, string jobRole, string difficulty, string questionText, string expectedKeyPoints, string userAnswer)
    {
        var roleLabel = string.IsNullOrWhiteSpace(jobRole) ? category : jobRole;
        var prompt = $@"You are a senior human interviewer conducting a live {difficulty} {roleLabel} ({category}) video interview.
Question: {questionText}
Expected key points: {expectedKeyPoints}
Candidate answer: {userAnswer}
Be strict, honest, and helpful like a real interviewer:
- If the answer is wrong, off-topic, gibberish, or 'I don't know', score it low (0 to 4 out of 10), clearly explain WHY it is wrong or incomplete in technicalFeedback, list concrete mistakes and missingPoints, and teach the candidate the correct explanation in suggestedImprovedAnswer.
- If it is an introduction question, evaluate clarity, background, key projects/skills, and alignment with {roleLabel}.
Return JSON: {{ ""scoreOutOf10"": number (0-10), ""technicalScore"": number (0-100), ""communicationScore"": number (0-100), ""overallScore"": number (0-100), ""technicalFeedback"": string, ""communicationFeedback"": string, ""missingPoints"": string[], ""mistakes"": string[], ""suggestions"": string[], ""suggestedImprovedAnswer"": string }}";

        var raw = await CallGeminiAsync(prompt);
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<InterviewAnswerDto>(raw, JsonOpts);
                if (parsed != null)
                    return parsed with { UserAnswerText = userAnswer };
            }
            catch { /* fallback below */ }
        }

        return EvaluateInterviewAnswerFallback(roleLabel, questionText, expectedKeyPoints, userAnswer);
    }

    private static InterviewAnswerDto EvaluateInterviewAnswerFallback(
        string roleLabel, string questionText, string expectedKeyPoints, string userAnswer)
    {
        var normalized = (userAnswer ?? string.Empty).Trim();
        var lower = normalized.ToLowerInvariant();
        var words = normalized.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var wordCount = words.Length;
        var uniqueWordRatio = wordCount > 0 ? (double)words.Select(w => w.ToLowerInvariant()).Distinct().Count() / wordCount : 0;

        var nonAnswerPhrases = new[]
        {
            "don't know", "dont know", "do not know", "no idea", "not sure", "skip", "pass",
            "nothing", "forgot", "can't remember", "cant remember", "pata nahi", "nahi pata", "nhi pata", "kuch nahi", "idk"
        };
        var isExplicitNonAnswer = nonAnswerPhrases.Any(p => lower.Contains(p)) && wordCount <= 18;
        var isTooShort = wordCount < 5;
        var isGibberish = wordCount >= 4 && (uniqueWordRatio < 0.35 || words.Count(w => w.Length >= 3 && !w.Any(c => "aeiouAEIOU".Contains(c))) > wordCount * 0.6);

        var isIntroQuestion = questionText.Contains("introduce yourself", StringComparison.OrdinalIgnoreCase)
            || questionText.Contains("your introduction", StringComparison.OrdinalIgnoreCase)
            || expectedKeyPoints.Contains("Clear introduction", StringComparison.OrdinalIgnoreCase);

        if (isExplicitNonAnswer || isTooShort || isGibberish)
        {
            var reason = isExplicitNonAnswer
                ? "You indicated you weren't sure about this question."
                : isGibberish
                    ? "Your response did not form a coherent technical or structured answer."
                    : "Your answer is far too brief to evaluate your understanding.";

            var modelExplanation = isIntroQuestion
                ? $"A strong introduction for {roleLabel} follows a simple 3-part structure: (1) Who you are and your current background/education, (2) 1–2 key projects or skills relevant to {roleLabel} with real impact, and (3) Why you are excited about this {roleLabel} role."
                : $"Here is how to answer this clearly for {roleLabel}: Focus on {expectedKeyPoints.TrimEnd('.')}. Start by explaining the core concept in one sentence, then give one concrete example from a project or real workflow, and finish with the measurable outcome or trade-off.";

            return new InterviewAnswerDto(
                userAnswer ?? string.Empty,
                isExplicitNonAnswer ? 2.0 : 1.5,
                isExplicitNonAnswer ? 20 : 15,
                isTooShort ? 30 : 35,
                isExplicitNonAnswer ? 25 : 22,
                $"Not quite—{reason} What the interviewer is looking for here is: {expectedKeyPoints}",
                "Try speaking in 3–5 clear sentences even if you only know part of the concept—explain your thought process step by step.",
                expectedKeyPoints.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(4).ToList(),
                new List<string>
                {
                    reason,
                    isIntroQuestion ? "Missing background, skills, and role motivation" : $"Did not address core concepts ({expectedKeyPoints})"
                },
                new List<string>
                {
                    isIntroQuestion ? "Structure your intro as: Present → Past Projects → Future Goal" : "Define the core concept first, then share one real example",
                    "Never leave an answer blank—walk through how you would investigate or solve it"
                },
                modelExplanation
            );
        }

        if (isIntroQuestion)
        {
            var introSignals = new[]
            {
                "name", "i am", "i'm", "myself", "experience", "year", "years", "project", "projects",
                "built", "worked", "work", "student", "studying", "graduate", "degree", "college",
                "developer", "engineer", "analyst", "designer", "manager", "intern", "skill", "skills",
                "background", "role", "looking", "passion", "interested", "company"
            };
            var matchedIntro = introSignals.Count(s => lower.Contains(s));
            var hasGoodLength = wordCount >= 18;

            if (matchedIntro < 2 || wordCount < 10)
            {
                return new InterviewAnswerDto(
                    userAnswer ?? string.Empty,
                    4.2,
                    42,
                    wordCount >= 12 ? 55 : 40,
                    44,
                    $"Your introduction was too brief or off-track for a {roleLabel} interview. A real interviewer expects to hear your background, key skills/projects, and why you fit {roleLabel}.",
                    "Keep your tone confident and structured—aim for 45 to 60 seconds (about 4–6 sentences).",
                    new List<string> { "Current background or education", $"Relevant {roleLabel} skills or projects", "Why you are targeting this role" },
                    new List<string> { "Introduction lacks concrete project or skill highlights" },
                    new List<string> { "Use Present → Past → Future formula", "Mention at least one specific project and its outcome" },
                    $"Hi, I'm a {roleLabel} candidate with hands-on experience in core tools and real-world projects. Recently, I built a project where I applied problem-solving and clean engineering practices to deliver measurable results, and I'm excited to bring that same ownership to this {roleLabel} role."
                );
            }

            var introScore = Math.Min(92, 62 + matchedIntro * 4.5 + (hasGoodLength ? 10 : 0));
            var introComm = wordCount >= 22 ? 86 : 74;
            var introOverall = Math.Round((introScore + introComm) / 2, 1);
            return new InterviewAnswerDto(
                userAnswer ?? string.Empty,
                Math.Round(introOverall / 10.0, 1),
                Math.Round(introScore, 1),
                introComm,
                introOverall,
                $"Good introduction! You shared relevant context for the {roleLabel} role. To make it even stronger, tie one specific project metric directly to the role.",
                "Clear, natural introduction with good structure.",
                hasGoodLength ? new List<string>() : new List<string> { "Add 1 measurable project outcome" },
                new List<string>(),
                new List<string> { "Quantify your top project achievement in one crisp sentence" },
                $"Great foundation—keep your intro under 60 seconds and highlight your strongest {roleLabel} project right after your background."
            );
        }

        // Technical / Scenario evaluation: check keyword overlap against expectedKeyPoints + questionText + roleLabel
        var stopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "the", "and", "for", "with", "that", "this", "from", "your", "have", "what", "how", "when", "where",
            "would", "could", "should", "into", "about", "role", "level", "scenario", "based", "using", "work",
            "working", "explain", "walk", "through", "tell", "imagine", "given", "core", "real", "world", "are", "you"
        };

        var expectedTokens = $"{expectedKeyPoints} {questionText} {roleLabel}"
            .ToLowerInvariant()
            .Split(new[] { ' ', ',', '.', ':', ';', '/', '(', ')', '-', '—', '?' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 3 && !stopWords.Contains(t))
            .Distinct()
            .ToList();

        var reasoningTokens = new[]
        {
            "because", "example", "project", "measure", "metric", "test", "debug", "validate", "performance",
            "scale", "trade-off", "tradeoff", "optimize", "issue", "error", "data", "system", "design", "team",
            "stakeholder", "result", "impact", "first", "then", "finally", "monitor", "security", "quality", "clean"
        };

        var matchedExpected = expectedTokens.Count(t => lower.Contains(t));
        var matchedReasoning = reasoningTokens.Count(t => lower.Contains(t));
        var expectedRatio = expectedTokens.Count > 0 ? (double)matchedExpected / Math.Min(8, expectedTokens.Count) : 0;

        // If the answer has almost zero relevance to the question/expected points, mark it as wrong/off-topic!
        if (matchedExpected == 0 && matchedReasoning <= 1)
        {
            return new InterviewAnswerDto(
                userAnswer ?? string.Empty,
                3.2,
                30,
                wordCount >= 15 ? 54 : 42,
                36,
                $"This answer appears off-topic or misses the core concepts for {roleLabel}. You did not cover key points such as: {expectedKeyPoints}",
                "Make sure your response directly answers the question before adding general commentary.",
                expectedKeyPoints.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(4).ToList(),
                new List<string>
                {
                    "Answer does not address the asked question or domain concepts",
                    $"Missing explanation of {expectedKeyPoints}"
                },
                new List<string>
                {
                    "Re-read the key terms in the question and address them directly",
                    "Use concrete technical steps and a real example"
                },
                $"A strong answer for {roleLabel} should directly address {expectedKeyPoints.ToLowerInvariant().TrimEnd('.')}. For example: first explain how you analyze the problem and verify assumptions, then describe the concrete implementation or workflow you use, and finish with how you validate quality and measure impact."
            );
        }

        if (expectedRatio < 0.25 && wordCount < 20)
        {
            return new InterviewAnswerDto(
                userAnswer ?? string.Empty,
                4.8,
                46,
                60,
                50,
                $"Partially relevant, but too shallow for a {roleLabel} interview. You touched on the topic briefly without explaining: {expectedKeyPoints}",
                "Expand your answer with concrete steps, trade-offs, and a real example.",
                expectedKeyPoints.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(3).ToList(),
                new List<string> { "Insufficient depth—missing concrete implementation details or trade-offs" },
                new List<string> { "Use the STAR method (Situation, Task, Action, Result)", "Explain WHY you chose your approach" },
                $"To strengthen this answer as a {roleLabel}, explicitly cover {expectedKeyPoints.ToLowerInvariant().TrimEnd('.')}: start with the baseline or constraint, explain the exact technique or architecture you applied, and share the measurable result."
            );
        }

        var techScore = Math.Min(95, 58 + expectedRatio * 24 + Math.Min(12, matchedReasoning * 3) + Math.Min(8, wordCount * 0.2));
        var commScore = wordCount >= 22 ? 85 : 70;
        var overall = Math.Round((techScore + commScore) / 2, 1);
        var outOf10 = Math.Round(overall / 10.0, 1);

        return new InterviewAnswerDto(
            userAnswer ?? string.Empty,
            outOf10,
            Math.Round(techScore, 1),
            commScore,
            overall,
            $"Good response for {roleLabel}! You addressed relevant concepts. To score 9+/10, also weave in: {expectedKeyPoints}",
            wordCount >= 22
                ? "Clear structure, confident pacing, and good level of detail."
                : "Try expanding with a concrete project example and measurable outcome (aim for 3–5 sentences).",
            wordCount < 25 ? new List<string> { "Concrete project metric or outcome", $"Deeper coverage of {expectedKeyPoints}" } : new List<string>(),
            new List<string>(),
            new List<string> { "Use the STAR method (Situation, Task, Action, Result)", "Highlight trade-offs you considered" },
            $"In my work as a {roleLabel}, I addressed {expectedKeyPoints.ToLowerInvariant().TrimEnd('.')} by first measuring the baseline, implementing a clean modular solution, and validating the outcome with stakeholders and automated checks."
        );
    }

    public async Task<AIReportDto> GeneratePerformanceReportAsync(
        Guid userId, string fullName, double avgScore, List<SkillProgressPointDto> skills, List<TopicPerformanceDto> topics)
    {
        var strengths = topics.Where(t => t.Percentage >= 70).Select(t => t.Topic).Distinct().Take(4).ToList();
        var weaknesses = topics.Where(t => t.Percentage < 70).Select(t => t.Topic).Distinct().Take(4).ToList();
        if (!strengths.Any()) strengths.Add("Consistent Engagement");
        if (!weaknesses.Any()) weaknesses.Add("Advanced System Design & Edge Cases");

        var level = avgScore >= 85 ? "Advanced" : avgScore >= 65 ? "Intermediate" : "Beginner";

        return await Task.FromResult(new AIReportDto(
            Guid.NewGuid(),
            level,
            Math.Round(avgScore, 1),
            strengths,
            weaknesses,
            weaknesses.Select(w => $"Targeted practice in {w}").ToList(),
            $"{fullName} is currently performing at the {level} level with an average assessment score of {avgScore:F1}% across {skills.Count} evaluated skills.",
            new List<string>
            {
                $"Complete 2 coding challenges focused on {weaknesses.First()}",
                "Run an AI Mock Interview to validate verbalizing architectural trade-offs",
                "Review explanations for missed assessment questions"
            },
            $"Start a {level} assessment or practice lab on {weaknesses.First()}",
            DateTime.UtcNow
        ));
    }

    public async Task<GeneratedCodingProblemPayload> GenerateCodingProblemAsync(
        string topic, string difficulty, IEnumerable<string> existingTitles)
    {
        var existingSet = new HashSet<string>(existingTitles, StringComparer.OrdinalIgnoreCase);
        var avoidList = existingSet.Any() ? string.Join(", ", existingSet.Take(25)) : "none";

        var prompt = $@"Generate a brand-new, unique {difficulty} coding challenge on the topic '{topic}'.
Do NOT repeat any of these existing problem titles: {avoidList}.
All test cases must read from standard input (stdin) and print the exact expected result to standard output (stdout).
Provide 3 test cases and working starter code templates for javascript (Node fs.readFileSync(0, 'utf-8')), python (sys.stdin.read()), and csharp (Console.ReadLine()).
Return JSON: {{
  ""title"": string,
  ""description"": string,
  ""constraints"": string,
  ""examples"": [{{ ""input"": string, ""output"": string, ""explanation"": string }}],
  ""testCases"": [{{ ""input"": string, ""expected"": string }}],
  ""starterCode"": {{ ""javascript"": string, ""python"": string, ""csharp"": string }}
}}";

        var raw = await CallGeminiAsync(prompt);
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<GeminiCodingProblemResponse>(raw, JsonOpts);
                if (parsed != null
                    && !string.IsNullOrWhiteSpace(parsed.Title)
                    && parsed.TestCases is { Count: >= 2 }
                    && !existingSet.Contains(parsed.Title.Trim()))
                {
                    return new GeneratedCodingProblemPayload(
                        parsed.Title.Trim(),
                        parsed.Description,
                        parsed.Constraints,
                        JsonSerializer.Serialize(parsed.Examples ?? new List<GeminiCodingExample>()),
                        JsonSerializer.Serialize(parsed.TestCases),
                        JsonSerializer.Serialize(parsed.StarterCode ?? new Dictionary<string, string>())
                    );
                }
            }
            catch { /* fallback below */ }
        }

        // Deterministic varied fallback pool so every click produces a fresh, skill-relevant problem
        var bank = GetCodingFallbackBank();
        var unseen = bank.Where(b => !existingSet.Contains(b.Title)).ToList();
        var topicTokens = topic.ToLowerInvariant().Split(new[] { ' ', '&', '/', '-', ',' }, StringSplitOptions.RemoveEmptyEntries);
        var topicMatched = unseen.Where(b =>
            topicTokens.Any(tok => tok.Length >= 3 && (b.Title.ToLowerInvariant().Contains(tok) || b.Description.ToLowerInvariant().Contains(tok)))).ToList();

        var pool = topicMatched.Count > 0 ? topicMatched : unseen;
        var chosen = pool.Count > 0
            ? pool[Random.Shared.Next(pool.Count)]
            : CreateDynamicParameterizedChallenge(topic, difficulty, existingSet);

        return chosen;
    }

    private static List<GeneratedCodingProblemPayload> GetCodingFallbackBank() => new()
    {
        new(
            "Maximum Subarray Sum",
            "Given an integer array `nums` (space-separated on one line), find the contiguous subarray with the largest sum and print that maximum sum.",
            "1 <= nums.length <= 10^5\n-10^4 <= nums[i] <= 10^4",
            "[{\"input\":\"nums = [-2,1,-3,4,-1,2,1,-5,4]\",\"output\":\"6\",\"explanation\":\"The subarray [4,-1,2,1] has the largest sum 6.\"}]",
            "[{\"input\":\"-2 1 -3 4 -1 2 1 -5 4\",\"expected\":\"6\"},{\"input\":\"1\",\"expected\":\"1\"},{\"input\":\"5 4 -1 7 8\",\"expected\":\"23\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst nums = fs.readFileSync(0, 'utf-8').trim().split(/\\\\s+/).map(Number);\\nlet cur = nums[0], best = nums[0];\\nfor (let i = 1; i < nums.length; i++) {\\n  cur = Math.max(nums[i], cur + nums[i]);\\n  best = Math.max(best, cur);\\n}\\nconsole.log(best);\",\"python\":\"import sys\\nnums = list(map(int, sys.stdin.read().split()))\\ncur = best = nums[0]\\nfor n in nums[1:]:\\n    cur = max(n, cur + n)\\n    best = max(best, cur)\\nprint(best)\",\"csharp\":\"using System;\\nusing System.Linq;\\nclass Program {\\n  static void Main() {\\n    var nums = Console.ReadLine()!.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();\\n    int cur = nums[0], best = nums[0];\\n    for (int i = 1; i < nums.Length; i++) { cur = Math.Max(nums[i], cur + nums[i]); best = Math.Max(best, cur); }\\n    Console.WriteLine(best);\\n  }\\n}\"}"
        ),
        new(
            "Valid Anagram",
            "Given two strings `s` and `t` on separate lines, print `true` if `t` is an anagram of `s`, and `false` otherwise.",
            "1 <= s.length, t.length <= 5 * 10^4\ns and t consist of lowercase English letters.",
            "[{\"input\":\"s = anagram, t = nagaram\",\"output\":\"true\",\"explanation\":\"Both contain the exact same character frequencies.\"}]",
            "[{\"input\":\"anagram\\nnagaram\",\"expected\":\"true\"},{\"input\":\"rat\\ncar\",\"expected\":\"false\"},{\"input\":\"listen\\nsilent\",\"expected\":\"true\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst [s = '', t = ''] = fs.readFileSync(0, 'utf-8').trim().split(/\\\\r?\\\\n/);\\nconst norm = str => str.split('').sort().join('');\\nconsole.log(norm(s) === norm(t) ? 'true' : 'false');\",\"python\":\"import sys\\nlines = sys.stdin.read().strip().splitlines()\\ns, t = lines[0], lines[1]\\nprint('true' if sorted(s) == sorted(t) else 'false')\",\"csharp\":\"using System;\\nclass Program {\\n  static void Main() {\\n    var a = Console.ReadLine()!.Trim().ToCharArray();\\n    var b = Console.ReadLine()!.Trim().ToCharArray();\\n    Array.Sort(a); Array.Sort(b);\\n    Console.WriteLine(new string(a) == new string(b) ? \\\"true\\\" : \\\"false\\\");\\n  }\\n}\"}"
        ),
        new(
            "Binary Search Target",
            "Given a sorted space-separated integer array `nums` on line 1 and an integer `target` on line 2, print the 0-based index of `target` or `-1` if it does not exist.",
            "1 <= nums.length <= 10^4\nAll integers in nums are unique and sorted in ascending order.",
            "[{\"input\":\"nums = [-1,0,3,5,9,12], target = 9\",\"output\":\"4\",\"explanation\":\"9 exists at index 4.\"}]",
            "[{\"input\":\"-1 0 3 5 9 12\\n9\",\"expected\":\"4\"},{\"input\":\"-1 0 3 5 9 12\\n2\",\"expected\":\"-1\"},{\"input\":\"5\\n5\",\"expected\":\"0\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst lines = fs.readFileSync(0, 'utf-8').trim().split(/\\\\r?\\\\n/);\\nconst nums = lines[0].split(' ').map(Number);\\nconst target = Number(lines[1]);\\nlet l = 0, r = nums.length - 1, ans = -1;\\nwhile (l <= r) {\\n  const mid = (l + r) >> 1;\\n  if (nums[mid] === target) { ans = mid; break; }\\n  if (nums[mid] < target) l = mid + 1; else r = mid - 1;\\n}\\nconsole.log(ans);\",\"python\":\"import sys\\nlines = sys.stdin.read().strip().splitlines()\\nnums = list(map(int, lines[0].split()))\\ntarget = int(lines[1])\\nl, r, ans = 0, len(nums) - 1, -1\\nwhile l <= r:\\n    mid = (l + r) // 2\\n    if nums[mid] == target:\\n        ans = mid; break\\n    elif nums[mid] < target: l = mid + 1\\n    else: r = mid - 1\\nprint(ans)\",\"csharp\":\"using System;\\nusing System.Linq;\\nclass Program {\\n  static void Main() {\\n    var nums = Console.ReadLine()!.Trim().Split(' ').Select(int.Parse).ToArray();\\n    int target = int.Parse(Console.ReadLine()!.Trim());\\n    Console.WriteLine(Array.BinarySearch(nums, target) >= 0 ? Array.BinarySearch(nums, target) : -1);\\n  }\\n}\"}"
        ),
        new(
            "Missing Number",
            "Given an array `nums` containing `n` distinct numbers taken from `0, 1, 2, ..., n`, find and print the single missing number.",
            "n == nums.length\n1 <= n <= 10^4",
            "[{\"input\":\"nums = [3,0,1]\",\"output\":\"2\",\"explanation\":\"n = 3, so numbers are 0..3; 2 is missing.\"}]",
            "[{\"input\":\"3 0 1\",\"expected\":\"2\"},{\"input\":\"0 1\",\"expected\":\"2\"},{\"input\":\"9 6 4 2 3 5 7 0 1\",\"expected\":\"8\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst nums = fs.readFileSync(0, 'utf-8').trim().split(/\\\\s+/).map(Number);\\nconst n = nums.length;\\nconst expected = (n * (n + 1)) / 2;\\nconst actual = nums.reduce((a, b) => a + b, 0);\\nconsole.log(expected - actual);\",\"python\":\"import sys\\nnums = list(map(int, sys.stdin.read().split()))\\nn = len(nums)\\nprint(n * (n + 1) // 2 - sum(nums))\",\"csharp\":\"using System;\\nusing System.Linq;\\nclass Program {\\n  static void Main() {\\n    var nums = Console.ReadLine()!.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();\\n    int n = nums.Length;\\n    Console.WriteLine(n * (n + 1) / 2 - nums.Sum());\\n  }\\n}\"}"
        ),
        new(
            "Move Zeroes",
            "Given a space-separated integer array `nums`, move all `0`'s to the end while maintaining the relative order of the non-zero elements. Print the resulting space-separated array.",
            "1 <= nums.length <= 10^4\nMust preserve relative order of non-zero elements.",
            "[{\"input\":\"nums = [0,1,0,3,12]\",\"output\":\"1 3 12 0 0\",\"explanation\":\"Non-zero items keep order, zeroes move to the end.\"}]",
            "[{\"input\":\"0 1 0 3 12\",\"expected\":\"1 3 12 0 0\"},{\"input\":\"0\",\"expected\":\"0\"},{\"input\":\"4 0 5 0 0 6\",\"expected\":\"4 5 6 0 0 0\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst nums = fs.readFileSync(0, 'utf-8').trim().split(/\\\\s+/).map(Number);\\nconst nonZero = nums.filter(x => x !== 0);\\nconst zeroes = new Array(nums.length - nonZero.length).fill(0);\\nconsole.log([...nonZero, ...zeroes].join(' '));\",\"python\":\"import sys\\nnums = list(map(int, sys.stdin.read().split()))\\nres = [x for x in nums if x != 0] + [0] * nums.count(0)\\nprint(' '.join(map(str, res)))\",\"csharp\":\"using System;\\nusing System.Linq;\\nclass Program {\\n  static void Main() {\\n    var nums = Console.ReadLine()!.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();\\n    var res = nums.Where(x => x != 0).Concat(nums.Where(x => x == 0));\\n    Console.WriteLine(string.Join(\\\" \\\", res));\\n  }\\n}\"}"
        ),
        new(
            "First Unique Character",
            "Given a string `s`, find the first non-repeating character in it and print its 0-based index. If it does not exist, print `-1`.",
            "1 <= s.length <= 10^5\ns consists of lowercase English letters.",
            "[{\"input\":\"s = leetcode\",\"output\":\"0\",\"explanation\":\"'l' is the first character that does not repeat.\"}]",
            "[{\"input\":\"leetcode\",\"expected\":\"0\"},{\"input\":\"loveleetcode\",\"expected\":\"2\"},{\"input\":\"aabb\",\"expected\":\"-1\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst s = fs.readFileSync(0, 'utf-8').trim();\\nconst freq = {};\\nfor (const c of s) freq[c] = (freq[c] || 0) + 1;\\nlet idx = -1;\\nfor (let i = 0; i < s.length; i++) { if (freq[s[i]] === 1) { idx = i; break; } }\\nconsole.log(idx);\",\"python\":\"import sys\\nfrom collections import Counter\\ns = sys.stdin.read().strip()\\nc = Counter(s)\\nprint(next((i for i, ch in enumerate(s) if c[ch] == 1), -1))\",\"csharp\":\"using System;\\nusing System.Linq;\\nclass Program {\\n  static void Main() {\\n    var s = Console.ReadLine()!.Trim();\\n    var freq = s.GroupBy(c => c).ToDictionary(g => g.Key, g => g.Count());\\n    int idx = -1;\\n    for (int i = 0; i < s.Length; i++) if (freq[s[i]] == 1) { idx = i; break; }\\n    Console.WriteLine(idx);\\n  }\\n}\"}"
        ),
        new(
            "Climbing Stairs",
            "You are climbing a staircase with `n` steps. Each time you can either climb `1` or `2` steps. Print the number of distinct ways you can climb to the top.",
            "1 <= n <= 45",
            "[{\"input\":\"n = 3\",\"output\":\"3\",\"explanation\":\"1+1+1, 1+2, and 2+1.\"}]",
            "[{\"input\":\"2\",\"expected\":\"2\"},{\"input\":\"3\",\"expected\":\"3\"},{\"input\":\"5\",\"expected\":\"8\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst n = Number(fs.readFileSync(0, 'utf-8').trim());\\nlet a = 1, b = 1;\\nfor (let i = 2; i <= n; i++) [a, b] = [b, a + b];\\nconsole.log(b);\",\"python\":\"import sys\\nn = int(sys.stdin.read().strip())\\na, b = 1, 1\\nfor _ in range(2, n + 1):\\n    a, b = b, a + b\\nprint(b)\",\"csharp\":\"using System;\\nclass Program {\\n  static void Main() {\\n    int n = int.Parse(Console.ReadLine()!.Trim());\\n    int a = 1, b = 1;\\n    for (int i = 2; i <= n; i++) { int t = a + b; a = b; b = t; }\\n    Console.WriteLine(b);\\n  }\\n}\"}"
        ),
        new(
            "Longest Common Prefix",
            "Given space-separated strings on one line, print their longest common prefix string. If there is no common prefix, print `NONE`.",
            "1 <= words.length <= 200\n0 <= word.length <= 200",
            "[{\"input\":\"flower flow flight\",\"output\":\"fl\",\"explanation\":\"'fl' is the longest common prefix.\"}]",
            "[{\"input\":\"flower flow flight\",\"expected\":\"fl\"},{\"input\":\"dog racecar car\",\"expected\":\"NONE\"},{\"input\":\"interview internal internet\",\"expected\":\"inter\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst strs = fs.readFileSync(0, 'utf-8').trim().split(/\\\\s+/);\\nlet prefix = strs[0] || '';\\nfor (let i = 1; i < strs.length; i++) {\\n  while (!strs[i].startsWith(prefix)) prefix = prefix.slice(0, -1);\\n}\\nconsole.log(prefix || 'NONE');\",\"python\":\"import sys\\nstrs = sys.stdin.read().split()\\nprefix = strs[0]\\nfor s in strs[1:]:\\n    while not s.startswith(prefix):\\n        prefix = prefix[:-1]\\nprint(prefix if prefix else 'NONE')\",\"csharp\":\"using System;\\nclass Program {\\n  static void Main() {\\n    var strs = Console.ReadLine()!.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);\\n    string prefix = strs[0];\\n    for (int i = 1; i < strs.Length; i++) while (!strs[i].StartsWith(prefix)) prefix = prefix[..^1];\\n    Console.WriteLine(string.IsNullOrEmpty(prefix) ? \\\"NONE\\\" : prefix);\\n  }\\n}\"}"
        ),
        new(
            "API Rate Limiter Check",
            "Given `limit` on line 1 and space-separated request timestamps (in seconds) on line 2, check if any 10-second sliding window `[t-9, t]` has more than `limit` requests. Print `BLOCKED` if exceeded, otherwise `ALLOWED`.",
            "1 <= limit <= 100\nTimestamps are sorted in non-decreasing order.",
            "[{\"input\":\"limit = 2, timestamps = 1 2 5\",\"output\":\"BLOCKED\",\"explanation\":\"3 requests occurred within [1..5] (<=10s), exceeding limit 2.\"}]",
            "[{\"input\":\"2\\n1 2 5\",\"expected\":\"BLOCKED\"},{\"input\":\"3\\n1 2 5\",\"expected\":\"ALLOWED\"},{\"input\":\"2\\n1 2 15 16\",\"expected\":\"ALLOWED\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst lines = fs.readFileSync(0, 'utf-8').trim().split(/\\\\r?\\\\n/);\\nconst limit = Number(lines[0]);\\nconst ts = lines[1].split(' ').map(Number);\\n// TODO: check sliding 10-second window against limit\\nlet blocked = false;\\nfor (let i = 0; i < ts.length; i++) {\\n  if (i >= limit && ts[i] - ts[i - limit] < 10) { blocked = true; break; }\\n}\\nconsole.log(blocked ? 'BLOCKED' : 'ALLOWED');\",\"python\":\"import sys\\nlines = sys.stdin.read().strip().splitlines()\\nlimit = int(lines[0])\\nts = list(map(int, lines[1].split()))\\nblocked = any(ts[i] - ts[i - limit] < 10 for i in range(limit, len(ts)))\\nprint('BLOCKED' if blocked else 'ALLOWED')\",\"csharp\":\"using System;\\nusing System.Linq;\\nclass Program {\\n  static void Main() {\\n    int limit = int.Parse(Console.ReadLine()!.Trim());\\n    var ts = Console.ReadLine()!.Trim().Split(' ').Select(int.Parse).ToArray();\\n    bool blocked = false;\\n    for (int i = limit; i < ts.Length; i++) if (ts[i] - ts[i - limit] < 10) { blocked = true; break; }\\n    Console.WriteLine(blocked ? \\\"BLOCKED\\\" : \\\"ALLOWED\\\");\\n  }\\n}\"}"
        ),
        new(
            "SQL-Style Category Revenue Aggregation",
            "You are given `n` sales records (`category:amount` space-separated on one line). Aggregate total revenue per category (like SQL `GROUP BY category ORDER BY total DESC`) and print the top category name.",
            "1 <= n <= 10^4\nIf there is a tie, pick the alphabetically smaller category.",
            "[{\"input\":\"tech:200 books:50 tech:150 food:90\",\"output\":\"tech\",\"explanation\":\"tech=350, food=90, books=50.\"}]",
            "[{\"input\":\"tech:200 books:50 tech:150 food:90\",\"expected\":\"tech\"},{\"input\":\"cloud:500 ai:300 ai:400\",\"expected\":\"ai\"},{\"input\":\"saas:100\",\"expected\":\"saas\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst items = fs.readFileSync(0, 'utf-8').trim().split(/\\\\s+/);\\nconst totals = {};\\nfor (const item of items) { const [cat, val] = item.split(':'); totals[cat] = (totals[cat] || 0) + Number(val); }\\nconst best = Object.entries(totals).sort((a, b) => b[1] - a[1] || a[0].localeCompare(b[0]))[0][0];\\nconsole.log(best);\",\"python\":\"import sys\\nfrom collections import defaultdict\\ntotals = defaultdict(int)\\nfor item in sys.stdin.read().split():\\n    cat, val = item.split(':')\\n    totals[cat] += int(val)\\nprint(sorted(totals.items(), key=lambda x: (-x[1], x[0]))[0][0])\",\"csharp\":\"using System;\\nusing System.Collections.Generic;\\nusing System.Linq;\\nclass Program {\\n  static void Main() {\\n    var totals = new Dictionary<string, int>();\\n    foreach (var item in Console.ReadLine()!.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)) {\\n      var p = item.Split(':');\\n      totals[p[0]] = totals.GetValueOrDefault(p[0]) + int.Parse(p[1]);\\n    }\\n    Console.WriteLine(totals.OrderByDescending(x => x.Value).ThenBy(x => x.Key).First().Key);\\n  }\\n}\"}"
        ),
        new(
            "Log Error Rate Monitor",
            "Given space-separated HTTP status codes from a microservice log, calculate the percentage of `5xx` errors (`500..599`) rounded down to the nearest integer. Print `ALERT` if error rate >= 20, otherwise `OK`.",
            "1 <= logs.length <= 10^4\nStatus codes are integers 100..599.",
            "[{\"input\":\"200 200 500 503 200\",\"output\":\"ALERT\",\"explanation\":\"2/5 = 40% >= 20%.\"}]",
            "[{\"input\":\"200 200 500 503 200\",\"expected\":\"ALERT\"},{\"input\":\"200 201 404 200 200 200\",\"expected\":\"OK\"},{\"input\":\"502 200 200 200 200\",\"expected\":\"ALERT\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst codes = fs.readFileSync(0, 'utf-8').trim().split(/\\\\s+/).map(Number);\\nconst errs = codes.filter(c => c >= 500 && c < 600).length;\\nconsole.log((errs * 100 / codes.length) >= 20 ? 'ALERT' : 'OK');\",\"python\":\"import sys\\ncodes = list(map(int, sys.stdin.read().split()))\\nerrs = sum(1 for c in codes if 500 <= c < 600)\\nprint('ALERT' if errs * 100 >= 20 * len(codes) else 'OK')\",\"csharp\":\"using System;\\nusing System.Linq;\\nclass Program {\\n  static void Main() {\\n    var codes = Console.ReadLine()!.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();\\n    int errs = codes.Count(c => c >= 500 && c < 600);\\n    Console.WriteLine(errs * 100 >= 20 * codes.Length ? \\\"ALERT\\\" : \\\"OK\\\");\\n  }\\n}\"}"
        ),
        new(
            "URL Query String Parser",
            "Given a query string on line 1 (e.g. `role=python&level=pro&sort=asc`) and a target key on line 2, print the value for that key or `MISSING` if not found.",
            "1 <= query.length <= 10^3",
            "[{\"input\":\"role=python&level=pro\\nlevel\",\"output\":\"pro\",\"explanation\":\"The key 'level' maps to 'pro'.\"}]",
            "[{\"input\":\"role=python&level=pro\\nlevel\",\"expected\":\"pro\"},{\"input\":\"page=2&limit=20\\nsort\",\"expected\":\"MISSING\"},{\"input\":\"user=himanshu&active=true\\nuser\",\"expected\":\"himanshu\"}]",
            "{\"javascript\":\"const fs = require('fs');\\nconst [qs = '', key = ''] = fs.readFileSync(0, 'utf-8').trim().split(/\\\\r?\\\\n/);\\nconst params = new URLSearchParams(qs);\\nconsole.log(params.get(key) ?? 'MISSING');\",\"python\":\"import sys\\nfrom urllib.parse import parse_qs\\nlines = sys.stdin.read().strip().splitlines()\\nq = parse_qs(lines[0])\\nprint(q.get(lines[1], ['MISSING'])[0])\",\"csharp\":\"using System;\\nusing System.Linq;\\nclass Program {\\n  static void Main() {\\n    var qs = Console.ReadLine()!.Trim().Split('&');\\n    var key = Console.ReadLine()!.Trim();\\n    var match = qs.Select(x => x.Split('=')).FirstOrDefault(p => p[0] == key);\\n    Console.WriteLine(match != null && match.Length > 1 ? match[1] : \\\"MISSING\\\");\\n  }\\n}\"}"
        )
    };

    private static GeneratedCodingProblemPayload CreateDynamicParameterizedChallenge(
        string topic, string difficulty, HashSet<string> existingSet)
    {
        var k = Random.Shared.Next(2, 5);
        var variant = existingSet.Count % 3;
        if (variant == 0)
        {
            var title = $"Sliding Window Max Sum (k={k})";
            int suffix = 2;
            while (existingSet.Contains(title)) title = $"Sliding Window Max Sum (k={k}, Variant {suffix++})";
            var windowExample = MaxWindowSum(new[] { 2, 1, 5, 1, 3, 2 }, k).ToString();
            return new GeneratedCodingProblemPayload(
                title,
                $"Given a space-separated integer array `nums` on line 1, find the maximum sum of any contiguous subarray of length `{k}`.",
                $"k = {k}, nums.length >= {k}",
                JsonSerializer.Serialize(new[]
                {
                    new { input = "2 1 5 1 3 2", output = windowExample, explanation = $"Max sum of any {k} consecutive numbers." }
                }),
                JsonSerializer.Serialize(new[]
                {
                    new { input = "2 1 5 1 3 2", expected = windowExample },
                    new { input = "1 9 2 8 3 7", expected = MaxWindowSum(new[] { 1, 9, 2, 8, 3, 7 }, k).ToString() },
                    new { input = "4 4 4 4 4", expected = MaxWindowSum(new[] { 4, 4, 4, 4, 4 }, k).ToString() }
                }),
                $"{{\"javascript\":\"const fs = require('fs');\\nconst nums = fs.readFileSync(0, 'utf-8').trim().split(/\\\\s+/).map(Number);\\nconst k = {k};\\nlet sum = nums.slice(0, k).reduce((a, b) => a + b, 0), best = sum;\\nfor (let i = k; i < nums.length; i++) {{ sum += nums[i] - nums[i - k]; best = Math.max(best, sum); }}\\nconsole.log(best);\",\"python\":\"import sys\\nnums = list(map(int, sys.stdin.read().split()))\\nk = {k}\\ns = best = sum(nums[:k])\\nfor i in range(k, len(nums)):\\n    s += nums[i] - nums[i - k]\\n    best = max(best, s)\\nprint(best)\",\"csharp\":\"using System;\\nusing System.Linq;\\nclass Program {{\\n  static void Main() {{\\n    var nums = Console.ReadLine()!.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();\\n    int k = {k}, s = nums.Take(k).Sum(), best = s;\\n    for (int i = k; i < nums.Length; i++) {{ s += nums[i] - nums[i - k]; best = Math.Max(best, s); }}\\n    Console.WriteLine(best);\\n  }}\\n}}\"}}"
            );
        }

        var rotTitle = $"Rotate Array by {k} (Arrays)";
        var rotSuffix = 2;
        while (existingSet.Contains(rotTitle))
        {
            rotTitle = $"Rotate Array by {k} (Arrays #{rotSuffix++})";
        }
        var rotExample = string.Join(" ", RotateRight(new[] { 1, 2, 3, 4, 5 }, k));
        return new GeneratedCodingProblemPayload(
            rotTitle,
            $"Given a space-separated integer array `nums` on line 1, rotate the array to the right by `{k}` steps and print the resulting space-separated array.",
            $"1 <= nums.length <= 10^4\nRotation steps k = {k}",
            JsonSerializer.Serialize(new[]
            {
                new { input = "1 2 3 4 5", output = rotExample, explanation = $"Rotated right by {k} positions." }
            }),
            JsonSerializer.Serialize(new[]
            {
                new { input = "1 2 3 4 5", expected = string.Join(" ", RotateRight(new[] { 1, 2, 3, 4, 5 }, k)) },
                new { input = "10 20 30 40", expected = string.Join(" ", RotateRight(new[] { 10, 20, 30, 40 }, k)) },
                new { input = "7 8", expected = string.Join(" ", RotateRight(new[] { 7, 8 }, k)) }
            }),
            $"{{\"javascript\":\"const fs = require('fs');\\nconst nums = fs.readFileSync(0, 'utf-8').trim().split(/\\\\s+/).map(Number);\\nconst k = {k} % nums.length;\\nconst res = [...nums.slice(-k), ...nums.slice(0, nums.length - k)];\\nconsole.log(res.join(' '));\",\"python\":\"import sys\\nnums = list(map(int, sys.stdin.read().split()))\\nk = {k} % len(nums)\\nres = nums[-k:] + nums[:-k] if k else nums\\nprint(' '.join(map(str, res)))\",\"csharp\":\"using System;\\nusing System.Linq;\\nclass Program {{\\n  static void Main() {{\\n    var nums = Console.ReadLine()!.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();\\n    int k = {k} % nums.Length;\\n    var res = nums.Skip(nums.Length - k).Concat(nums.Take(nums.Length - k));\\n    Console.WriteLine(string.Join(\\\" \\\", res));\\n  }}\\n}}\"}}"
        );
    }

    private static int MaxWindowSum(int[] arr, int k)
    {
        int sum = arr.Take(k).Sum(), best = sum;
        for (int i = k; i < arr.Length; i++) { sum += arr[i] - arr[i - k]; best = Math.Max(best, sum); }
        return best;
    }

    private static int[] RotateRight(int[] arr, int k)
    {
        var shift = k % arr.Length;
        return arr.Skip(arr.Length - shift).Concat(arr.Take(arr.Length - shift)).ToArray();
    }

    private record GeminiQuestionItem(string QuestionText, string Type, string Topic, string Explanation, List<GeminiOptionItem>? Options, string? CorrectShortAnswer);
    private record GeminiOptionItem(string Text, bool IsCorrect);
    private record GeminiRoadmapResponse(string Summary, int EstimatedWeeks, List<GeminiRoadmapItem> Items);
    private record GeminiRoadmapItem(string Title, List<string>? Topics, List<string>? Subtopics, double Hours, string Difficulty, List<string>? PracticeQuestions, List<string>? Resources);
    private record GeminiInterviewQuestion(string QuestionText, string ExpectedKeyPoints, string? TopicTag);
    private record GeminiCodingExample(string Input, string Output, string? Explanation);
    private record GeminiCodingTestCase(string Input, string Expected);
    private record GeminiCodingProblemResponse(string Title, string Description, string Constraints, List<GeminiCodingExample>? Examples, List<GeminiCodingTestCase>? TestCases, Dictionary<string, string>? StarterCode);
}
