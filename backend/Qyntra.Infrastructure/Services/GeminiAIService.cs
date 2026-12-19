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

        var model = _config["Gemini:Model"] ?? "gemini-2.5-flash";
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        var payload = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            },
            generationConfig = new
            {
                temperature = 0.4,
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
        var prompt = $@"Generate {count} technical assessment questions for skill '{skillName}' at '{difficulty}' difficulty.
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

        // Deterministic fallback questions
        var list = new List<(string, QuestionType, string, string, List<(string, bool)>, string?)>
        {
            ($"Which architectural practice is most critical when scaling {skillName} applications at the {difficulty} level?",
                QuestionType.MultipleChoice, $"{skillName} Architecture",
                $"Separation of concerns, clear interfaces, and automated testing keep {skillName} codebases maintainable at scale.",
                new List<(string, bool)>
                {
                    ("Modular separation of concerns and automated testing", true),
                    ("Putting all business logic in a single global file", false),
                    ("Disabling error handling in production", false),
                    ("Hardcoding environment secrets in source control", false)
                }, null),
            ($"In {skillName}, writing idempotent and deterministic functions simplifies debugging and concurrency.",
                QuestionType.TrueFalse, $"{skillName} Best Practices",
                "Pure or idempotent operations reduce side effects and make concurrent execution predictable.",
                new List<(string, bool)> { ("True", true), ("False", false) }, null),
            ($"What is a primary benefit of profiling and benchmarking {skillName} code before optimizing?",
                QuestionType.MultipleChoice, "Performance",
                "Measuring bottlenecks first prevents premature optimization and focuses effort on real hot paths.",
                new List<(string, bool)>
                {
                    ("It identifies actual bottlenecks using data rather than guesswork", true),
                    ("It eliminates the need for version control", false),
                    ("It doubles memory usage intentionally", false),
                    ("It skips type checking", false)
                }, null),
            ($"Briefly explain why input validation at system boundaries is essential in {skillName}.",
                QuestionType.ShortAnswer, "Security & Reliability",
                "Validating at boundaries prevents injection attacks, malformed state, and cascading failures.",
                new List<(string, bool)>(), "Prevents invalid data, security vulnerabilities, and runtime failures")
        };

        return list.Take(Math.Clamp(count, 1, list.Count)).ToList();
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

        var prompt = $@"You are an expert interviewer conducting a live video-call interview for '{roleLabel}' (Category: '{category}').
Configuration:
- Difficulty: {difficulty}
- Interview Type: {interviewType}
- Experience Level: {experienceLevel}
- Company Type: {companyType ?? "Modern Tech / Enterprise"}
- Focus Skills: {specificSkills ?? "Role core competencies"}
{(hasJd ? $"Job Description:\n{jdSnippet}\n" : "")}
{(hasResume ? $"Candidate Resume:\n{resumeSnippet}\n" : "")}

Generate exactly {count} realistic, role-accurate interview questions:
- Question 1 MUST welcome the candidate to the video call, acknowledge their resume/target role ({roleLabel}), and ask for their self-introduction and key project/experience walkthrough.
- Questions 2 to {count} MUST be deeply relevant to '{roleLabel}', {interviewType} style, {difficulty} difficulty, and {(hasJd ? "extracted directly from the Job Description and " : "")}{(hasResume ? "the candidate's Resume" : "industry best practices")}.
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

        // Dynamic skill extraction from JD + Resume + SpecificSkills
        var combinedContext = $"{specificSkills} {jdSnippet} {resumeSnippet}";
        var knownSkills = new[]
        {
            "SQL", "Excel", "Power BI", "Tableau", "Python", "ASP.NET Core", "C#", "Entity Framework",
            "React", "Next.js", "TypeScript", "JavaScript", "AWS", "Azure", "Docker", "Kubernetes",
            "Machine Learning", "LLM", "RAG", "Vector Database", "Cybersecurity", "SIEM", "Figma",
            "Accounting", "Financial Modeling", "SEO", "Selenium", "Playwright", "Flutter", "Java", "System Design"
        };
        var extracted = knownSkills.Where(s => combinedContext.Contains(s, StringComparison.OrdinalIgnoreCase)).Distinct().ToList();
        var s1 = extracted.ElementAtOrDefault(0) ?? roleLabel;
        var s2 = extracted.ElementAtOrDefault(1) ?? (string.IsNullOrWhiteSpace(specificSkills) ? roleLabel : specificSkills.Split(',')[0].Trim());
        var s3 = extracted.ElementAtOrDefault(2) ?? category;

        var bank = new List<(string QuestionText, string ExpectedKeyPoints, string TopicTag)>
        {
            (hasResume
                ? $"Welcome to the video call! I've reviewed your resume for the {roleLabel} role. Could you introduce yourself and walk me through your background and key projects?"
                : $"Welcome to the video call! Let's start with your introduction—tell me about your background and why you are targeting the {roleLabel} role ({experienceLevel}).",
                "Clear introduction, relevant background, key achievements, and alignment with the role.", "Introduction"),
            (hasJd
                ? $"Based on the job description, {s1} is a core requirement for this {roleLabel} position. How have you applied {s1} in a real-world scenario, and what measurable impact did it have?"
                : $"Looking at the {roleLabel} role at {difficulty} level, walk me through how you architect or execute a real-world deliverable using {s1}.",
                $"Practical mastery of {s1}, concrete example, and measurable outcomes.", s1),
            ($"In a {interviewType} scenario for {roleLabel}, how do you approach debugging, quality assurance, or edge cases when working with {s2}?",
                $"Root-cause analysis, validation, testing, and trade-offs in {s2}.", s2),
            ($"Imagine you are collaborating with cross-functional stakeholders as a {roleLabel} ({experienceLevel}). Tell me about a tough trade-off or tight deadline involving {s3} and how you resolved it.",
                "Communication clarity, prioritization, stakeholder alignment, and technical judgment.", "Scenario & Behavioral"),
            ($"At the {difficulty} bar for {roleLabel}, what are the top 3 best practices or performance optimizations you enforce in your daily workflow?",
                "Best practices, scalability/efficiency, maintainability, and continuous improvement.", "Best Practices"),
            ($"If you were given a legacy or messy {s1} workflow on day one as a {roleLabel}, how would you audit, stabilize, and improve it?",
                "Structured auditing, incremental refactoring, metrics, and risk mitigation.", s1),
            ($"How do you stay current with evolving tools and security/compliance standards in {category}?",
                "Continuous learning, security mindset, and practical adoption.", "Growth & Standards")
        };

        var result = new List<(string, string, string)>();
        for (int i = 0; i < count; i++)
        {
            var template = bank[i % bank.Count];
            if (i >= bank.Count)
            {
                result.Add(($"Follow-up #{i + 1} ({roleLabel} · {difficulty}): Dive deeper into {s2}—how would you handle scale, edge cases, or stakeholder constraints?", template.ExpectedKeyPoints, s2));
            }
            else
            {
                result.Add(template);
            }
        }
        return result;
    }

    public async Task<InterviewAnswerDto> EvaluateInterviewAnswerAsync(
        string category, string jobRole, string difficulty, string questionText, string expectedKeyPoints, string userAnswer)
    {
        var roleLabel = string.IsNullOrWhiteSpace(jobRole) ? category : jobRole;
        var prompt = $@"Evaluate this {difficulty} {roleLabel} ({category}) interview answer.
Question: {questionText}
Expected key points: {expectedKeyPoints}
Candidate answer: {userAnswer}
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

        var wordCount = userAnswer.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        var techScore = Math.Min(95, 56 + Math.Min(34, wordCount * 0.85));
        var commScore = wordCount >= 22 ? 85 : 68;
        var overall = Math.Round((techScore + commScore) / 2, 1);
        var outOf10 = Math.Round(overall / 10.0, 1);

        return new InterviewAnswerDto(
            userAnswer,
            outOf10,
            Math.Round(techScore, 1),
            commScore,
            overall,
            $"Solid response for {roleLabel}. Ensure you explicitly cover: {expectedKeyPoints}",
            wordCount >= 22
                ? "Clear structure, confident pacing, and good level of detail."
                : "Try expanding with a concrete project example and measurable outcome (aim for 3–5 sentences).",
            wordCount < 25 ? new List<string> { "Concrete project metric or outcome", $"Explicit mention of {expectedKeyPoints}" } : new List<string>(),
            wordCount < 10 ? new List<string> { "Answer is too brief for a senior/production bar" } : new List<string>(),
            new List<string> { "Use the STAR method (Situation, Task, Action, Result)", "Highlight trade-offs you considered" },
            $"In my work as a {roleLabel}, I addressed {expectedKeyPoints.ToLowerInvariant()} by first measuring the baseline, implementing a clean modular solution, and validating the outcome with stakeholders and automated checks."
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

    private record GeminiQuestionItem(string QuestionText, string Type, string Topic, string Explanation, List<GeminiOptionItem>? Options, string? CorrectShortAnswer);
    private record GeminiOptionItem(string Text, bool IsCorrect);
    private record GeminiRoadmapResponse(string Summary, int EstimatedWeeks, List<GeminiRoadmapItem> Items);
    private record GeminiRoadmapItem(string Title, List<string>? Topics, List<string>? Subtopics, double Hours, string Difficulty, List<string>? PracticeQuestions, List<string>? Resources);
    private record GeminiInterviewQuestion(string QuestionText, string ExpectedKeyPoints, string? TopicTag);
}
