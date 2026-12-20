using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Qyntra.Domain.Entities;
using Qyntra.Domain.Enums;

namespace Qyntra.Infrastructure.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        QyntraDbContext db,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager)
    {
        await db.Database.MigrateAsync();
        await InterviewCatalogSeeder.SeedAsync(db);
        await ExtendedSkillsSeeder.SeedAsync(db);

        if (!await db.SubscriptionPlans.AnyAsync())
        {
            db.SubscriptionPlans.AddRange(
                new SubscriptionPlan
                {
                    Code = "FREE",
                    Name = "Free",
                    Description = "Start your baseline technical skill evaluation.",
                    PriceInPaise = 0,
                    Currency = "INR",
                    DurationDays = 30,
                    FeaturesJson = "[\"Basic skill assessments\",\"Limited AI interviews\",\"Basic analytics\"]",
                    AssessmentLimit = 5,
                    InterviewLimit = 3,
                    IsPopular = false,
                    IsActive = true,
                    DisplayOrder = 1
                },
                new SubscriptionPlan
                {
                    Code = "PRO",
                    Name = "Pro",
                    Description = "For active job seekers & developers leveling up fast.",
                    PriceInPaise = 29900, // ₹299/month
                    Currency = "INR",
                    DurationDays = 30,
                    FeaturesJson = "[\"Advanced AI interviews\",\"Advanced assessments\",\"Detailed AI reports\",\"Personalized learning roadmap\"]",
                    AssessmentLimit = -1,
                    InterviewLimit = -1,
                    IsPopular = true,
                    IsActive = true,
                    DisplayOrder = 2
                },
                new SubscriptionPlan
                {
                    Code = "PREMIUM",
                    Name = "Premium",
                    Description = "Complete mastery with resume-based interviews & coding.",
                    PriceInPaise = 59900, // ₹599/month
                    Currency = "INR",
                    DurationDays = 30,
                    FeaturesJson = "[\"All Pro features\",\"Advanced coding practice\",\"Resume-based interviews\",\"Premium learning resources\",\"Verified PDF certificates\"]",
                    AssessmentLimit = -1,
                    InterviewLimit = -1,
                    IsPopular = false,
                    IsActive = true,
                    DisplayOrder = 3
                }
            );
            await db.SaveChangesAsync();
        }

        // 1. Seed Roles
        var roles = new[]
        {
            ("Admin", "Platform administrator with full management access"),
            ("Instructor", "Course creator and assessment reviewer"),
            ("Student", "Learner taking assessments, coding challenges, and courses")
        };

        foreach (var (roleName, desc) in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole
                {
                    Name = roleName,
                    Description = desc
                });
            }
        }

        // 2. Seed Users
        var oldAdmin = await userManager.FindByEmailAsync("admin@qyntra.ai");
        var targetAdmin = await userManager.FindByEmailAsync("qyntraa@gmail.com");
        if (oldAdmin != null && targetAdmin == null)
        {
            oldAdmin.Email = "qyntraa@gmail.com";
            oldAdmin.UserName = "qyntraa@gmail.com";
            oldAdmin.FullName = "Himanshu Kumar Singh";
            await userManager.UpdateAsync(oldAdmin);
        }

        var adminUser = await EnsureUserAsync(userManager, db, "qyntraa@gmail.com", "Himanshu Kumar Singh", "Himanshu@22009", "Admin",
            "Platform Architect & Lead Administrator", "Platform Admin", "System Administration");
        if (adminUser.FullName != "Himanshu Kumar Singh")
        {
            adminUser.FullName = "Himanshu Kumar Singh";
            await userManager.UpdateAsync(adminUser);
        }
        if (!await userManager.CheckPasswordAsync(adminUser, "Himanshu@22009"))
        {
            await userManager.RemovePasswordAsync(adminUser);
            await userManager.AddPasswordAsync(adminUser, "Himanshu@22009");
        }
        var instructorUser = await EnsureUserAsync(userManager, db, "instructor@qyntra.ai", "Elena Rostova", "Instructor@12345", "Instructor",
            "Principal .NET & Full Stack Instructor", "Senior Instructor", "Software Engineering");
        var studentUser = await EnsureUserAsync(userManager, db, "student@qyntra.ai", "Rohan Sharma", "Student@12345", "Student",
            "Aspiring Full Stack .NET & Next.js Engineer", "Final Year CS Student", "ASP.NET Full Stack Developer");

        // 3. Seed Skill Categories & Skills
        if (!await db.SkillCategories.AnyAsync())
        {
            var catProg = new SkillCategory { Name = "Programming", Slug = "programming", Description = "Core general-purpose and systems programming languages.", IconName = "Code2", DisplayOrder = 1 };
            var catFront = new SkillCategory { Name = "Frontend", Slug = "frontend", Description = "Modern UI frameworks, styling systems, and browser APIs.", IconName = "Layout", DisplayOrder = 2 };
            var catBack = new SkillCategory { Name = "Backend", Slug = "backend", Description = "Server-side frameworks, REST APIs, and distributed architectures.", IconName = "Server", DisplayOrder = 3 };
            var catDb = new SkillCategory { Name = "Database", Slug = "database", Description = "Relational and NoSQL data modeling, indexing, and query optimization.", IconName = "Database", DisplayOrder = 4 };
            var catOther = new SkillCategory { Name = "CS Fundamentals & Tools", Slug = "cs-fundamentals", Description = "Data structures, algorithms, OS, networking, and version control.", IconName = "Cpu", DisplayOrder = 5 };

            db.SkillCategories.AddRange(catProg, catFront, catBack, catDb, catOther);
            await db.SaveChangesAsync();

            var skills = new List<Skill>
            {
                // Programming
                new() { SkillCategoryId = catProg.Id, Name = "C#", Slug = "csharp", Description = "Modern C# (.NET 10), LINQ, async/await, and OOP.", IsPopular = true },
                new() { SkillCategoryId = catProg.Id, Name = "Java", Slug = "java", Description = "Core Java, JVM internals, Streams, and concurrency.", IsPopular = false },
                new() { SkillCategoryId = catProg.Id, Name = "Python", Slug = "python", Description = "Pythonic patterns, typing, data structures, and scripting.", IsPopular = true },
                new() { SkillCategoryId = catProg.Id, Name = "JavaScript", Slug = "javascript", Description = "ES2024+, closures, event loop, and async patterns.", IsPopular = true },
                new() { SkillCategoryId = catProg.Id, Name = "TypeScript", Slug = "typescript", Description = "Strict type systems, generics, and utility types.", IsPopular = true },
                new() { SkillCategoryId = catProg.Id, Name = "C++", Slug = "cpp", Description = "STL, memory management, pointers, and modern C++.", IsPopular = false },
                // Frontend
                new() { SkillCategoryId = catFront.Id, Name = "HTML", Slug = "html", Description = "Semantic HTML5, accessibility, and SEO structure.", IsPopular = false },
                new() { SkillCategoryId = catFront.Id, Name = "CSS", Slug = "css", Description = "Flexbox, Grid, animations, and responsive design.", IsPopular = false },
                new() { SkillCategoryId = catFront.Id, Name = "React.js", Slug = "react", Description = "Hooks, state architecture, server components, and performance.", IsPopular = true },
                new() { SkillCategoryId = catFront.Id, Name = "Next.js", Slug = "nextjs", Description = "App Router, SSR/RSC, routing, and API integration.", IsPopular = true },
                new() { SkillCategoryId = catFront.Id, Name = "Angular", Slug = "angular", Description = "RxJS, signals, dependency injection, and TypeScript.", IsPopular = false },
                new() { SkillCategoryId = catFront.Id, Name = "Bootstrap", Slug = "bootstrap", Description = "Responsive grid system and UI component utilities.", IsPopular = false },
                new() { SkillCategoryId = catFront.Id, Name = "Tailwind CSS", Slug = "tailwind-css", Description = "Utility-first design systems and responsive tokens.", IsPopular = false },
                // Backend
                new() { SkillCategoryId = catBack.Id, Name = "ASP.NET Core", Slug = "aspnet-core", Description = "Middleware, DI, EF Core, Identity, and production APIs.", IsPopular = true },
                new() { SkillCategoryId = catBack.Id, Name = "ASP.NET MVC", Slug = "aspnet-mvc", Description = "Controllers, Razor views, model binding, and filters.", IsPopular = false },
                new() { SkillCategoryId = catBack.Id, Name = "Web API", Slug = "web-api", Description = "RESTful conventions, OpenAPI, versioning, and security.", IsPopular = false },
                new() { SkillCategoryId = catBack.Id, Name = "Node.js", Slug = "nodejs", Description = "Event-driven runtime, streams, Express/Fastify.", IsPopular = false },
                new() { SkillCategoryId = catBack.Id, Name = "REST API", Slug = "rest-api", Description = "HTTP semantics, status codes, caching, and pagination.", IsPopular = false },
                // Database
                new() { SkillCategoryId = catDb.Id, Name = "SQL Server", Slug = "sql-server", Description = "T-SQL, execution plans, indexing, and transactions.", IsPopular = true },
                new() { SkillCategoryId = catDb.Id, Name = "MySQL", Slug = "mysql", Description = "InnoDB, joins, normalization, and query tuning.", IsPopular = false },
                new() { SkillCategoryId = catDb.Id, Name = "PostgreSQL", Slug = "postgresql", Description = "JSONB, CTEs, window functions, and MVCC.", IsPopular = false },
                new() { SkillCategoryId = catDb.Id, Name = "MongoDB", Slug = "mongodb", Description = "Document modeling, aggregation pipelines, and indexes.", IsPopular = false },
                // Other
                new() { SkillCategoryId = catOther.Id, Name = "Data Structures", Slug = "data-structures", Description = "Arrays, trees, graphs, heaps, and hash tables.", IsPopular = true },
                new() { SkillCategoryId = catOther.Id, Name = "Algorithms", Slug = "algorithms", Description = "Sorting, searching, dynamic programming, and greedy.", IsPopular = true },
                new() { SkillCategoryId = catOther.Id, Name = "Operating Systems", Slug = "operating-systems", Description = "Processes, threads, deadlocks, and virtual memory.", IsPopular = false },
                new() { SkillCategoryId = catOther.Id, Name = "Computer Networks", Slug = "computer-networks", Description = "TCP/IP, HTTP/TLS, DNS, and load balancing.", IsPopular = false },
                new() { SkillCategoryId = catOther.Id, Name = "DBMS", Slug = "dbms", Description = "ACID properties, normalization, and concurrency control.", IsPopular = false },
                new() { SkillCategoryId = catOther.Id, Name = "Git and GitHub", Slug = "git-github", Description = "Branching, rebasing, pull requests, and CI workflows.", IsPopular = false }
            };

            db.Skills.AddRange(skills);
            await db.SaveChangesAsync();

            // 4. Seed Assessments & Questions
            var csharpSkill = skills.First(s => s.Slug == "csharp");
            var reactSkill = skills.First(s => s.Slug == "react");
            var aspnetSkill = skills.First(s => s.Slug == "aspnet-core");
            var sqlSkill = skills.First(s => s.Slug == "sql-server");
            var dsaSkill = skills.First(s => s.Slug == "data-structures");

            var assessments = new List<Assessment>
            {
                CreateAssessment(csharpSkill.Id, "C# & .NET Core Foundations", "Evaluate your command of C# syntax, LINQ, async/await, and memory management.", DifficultyLevel.Intermediate, 20, new (string, QuestionType, string, string, (string, bool)[], string?)[]
                {
                    ("Which keyword enables asynchronous method execution without blocking the calling thread in C#?", QuestionType.MultipleChoice, "Async/Await", "The `await` operator yields control back to the caller until the awaited Task completes.", new[] { ("await", true), ("yield", false), ("lock", false), ("volatile", false) }, null),
                    ("In C#, `IEnumerable<T>` executes LINQ queries immediately upon definition.", QuestionType.TrueFalse, "LINQ", "`IEnumerable<T>` uses deferred execution; queries execute when enumerated (e.g., `ToList()`, `foreach`).", new[] { ("True", false), ("False", true) }, null),
                    ("Which C# type is a value type allocated on the stack (when not boxed)?", QuestionType.MultipleChoice, "Memory & Types", "`struct` is a value type in C#, whereas `class`, `delegate`, and `string` are reference types.", new[] { ("struct", true), ("class", false), ("interface", false), ("string", false) }, null),
                    ("What does `using` statement guarantee when working with `IDisposable` objects?", QuestionType.ShortAnswer, "Resource Management", "The `using` statement compiles to a `try/finally` block that calls `Dispose()` even if an exception occurs.", Array.Empty<(string, bool)>(), "It guarantees Dispose is called automatically when leaving scope")
                }),
                CreateAssessment(reactSkill.Id, "React.js & Hooks Architecture", "Test your knowledge of React hooks, rendering lifecycle, memoization, and state management.", DifficultyLevel.Intermediate, 20, new (string, QuestionType, string, string, (string, bool)[], string?)[]
                {
                    ("Which hook should you use to persist a mutable value across renders without triggering a re-render?", QuestionType.MultipleChoice, "Hooks", "`useRef` returns a mutable ref object whose `.current` property persists without causing re-renders.", new[] { ("useRef", true), ("useState", false), ("useEffect", false), ("useMemo", false) }, null),
                    ("Calling `setState` in React 19 inside event handlers automatically batches multiple updates into a single render.", QuestionType.TrueFalse, "Rendering", "React 18+ and 19 automatically batch state updates across event handlers, promises, and timeouts.", new[] { ("True", true), ("False", false) }, null),
                    ("Why should array indices generally NOT be used as `key` props in dynamic lists?", QuestionType.MultipleChoice, "Reconciliation", "Using array indices causes React to misidentify elements when items are reordered, inserted, or deleted.", new[] { ("It breaks component state and reconciliation when items reorder", true), ("It throws a syntax error in JSX", false), ("It disables CSS transitions", false), ("It prevents useEffect from running", false) }, null)
                }),
                CreateAssessment(aspnetSkill.Id, "ASP.NET Core Web API & Security", "Assess your understanding of middleware pipelines, dependency injection, EF Core, and JWT auth.", DifficultyLevel.Advanced, 25, new (string, QuestionType, string, string, (string, bool)[], string?)[]
                {
                    ("Which DI service lifetime creates a single instance per HTTP request in ASP.NET Core?", QuestionType.MultipleChoice, "Dependency Injection", "`Scoped` services are created once per client request (scope).", new[] { ("Scoped", true), ("Transient", false), ("Singleton", false), ("Static", false) }, null),
                    ("In ASP.NET Core, `app.UseAuthorization()` must be registered before `app.UseAuthentication()`.", QuestionType.TrueFalse, "Middleware Pipeline", "Authentication must run before Authorization so `HttpContext.User` is populated before policies are evaluated.", new[] { ("True", false), ("False", true) }, null),
                    ("What method on `IQueryable<T>` in EF Core disables change tracking for read-only queries?", QuestionType.ShortAnswer, "Entity Framework Core", "`.AsNoTracking()` improves read query performance by skipping change tracker snapshots.", Array.Empty<(string, bool)>(), "AsNoTracking")
                }),
                CreateAssessment(sqlSkill.Id, "SQL Server & Query Optimization", "Measure your expertise in T-SQL, indexing strategies, execution plans, and ACID transactions.", DifficultyLevel.Intermediate, 20, new (string, QuestionType, string, string, (string, bool)[], string?)[]
                {
                    ("How many clustered indexes can a single SQL Server table have?", QuestionType.MultipleChoice, "Indexing", "A table can have only one clustered index because it determines the physical sort order of the data rows.", new[] { ("1", true), ("2", false), ("16", false), ("Unlimited", false) }, null),
                    ("A `LEFT JOIN` returns all rows from the right table even if there are no matches in the left table.", QuestionType.TrueFalse, "Joins", "`LEFT JOIN` preserves all rows from the left table and returns NULL for unmatched right-table columns.", new[] { ("True", false), ("False", true) }, null)
                })
            };

            db.Assessments.AddRange(assessments);
            await db.SaveChangesAsync();

            // 5. Seed Coding Problems
            var problems = new List<CodingProblem>
            {
                new()
                {
                    SkillId = dsaSkill.Id,
                    Title = "Two Sum",
                    Slug = "two-sum",
                    Difficulty = DifficultyLevel.Beginner,
                    Description = "Given an array of integers `nums` and an integer `target`, return indices of the two numbers such that they add up to `target`. You may assume each input has exactly one solution.",
                    Constraints = "2 <= nums.length <= 10^4\n-10^9 <= nums[i] <= 10^9\nOnly one valid answer exists.",
                    ExamplesJson = "[{\"input\":\"nums = [2,7,11,15], target = 9\",\"output\":\"[0,1]\",\"explanation\":\"nums[0] + nums[1] == 9\"}]",
                    TestCasesJson = "[{\"input\":\"2 7 11 15\\n9\",\"expected\":\"0 1\"},{\"input\":\"3 2 4\\n6\",\"expected\":\"1 2\"},{\"input\":\"3 3\\n6\",\"expected\":\"0 1\"}]",
                    StarterCodeJson = "{\"javascript\":\"// Read lines from stdin\\nconst fs = require('fs');\\nconst lines = fs.readFileSync(0, 'utf-8').trim().split(/\\\\r?\\\\n/);\\nconst nums = lines[0].split(' ').map(Number);\\nconst target = Number(lines[1]);\\n\\nfunction twoSum(nums, target) {\\n  const map = new Map();\\n  for (let i = 0; i < nums.length; i++) {\\n    const comp = target - nums[i];\\n    if (map.has(comp)) return [map.get(comp), i];\\n    map.set(nums[i], i);\\n  }\\n  return [];\\n}\\nconsole.log(twoSum(nums, target).join(' '));\",\"python\":\"import sys\\nlines = sys.stdin.read().strip().splitlines()\\nnums = list(map(int, lines[0].split()))\\ntarget = int(lines[1])\\nseen = {}\\nfor i, n in enumerate(nums):\\n    if target - n in seen:\\n        print(seen[target - n], i)\\n        break\\n    seen[n] = i\",\"csharp\":\"using System;\\nusing System.Collections.Generic;\\nclass Program {\\n  static void Main() {\\n    var parts = Console.ReadLine()!.Split(' ');\\n    int target = int.Parse(Console.ReadLine()!);\\n    var map = new Dictionary<int, int>();\\n    for (int i = 0; i < parts.Length; i++) {\\n      int n = int.Parse(parts[i]);\\n      if (map.TryGetValue(target - n, out int j)) { Console.WriteLine($\\\"{j} {i}\\\"); return; }\\n      map[n] = i;\\n    }\\n  }\\n}\"}",
                    TimeLimitMs = 3000,
                    MemoryLimitMb = 128
                },
                new()
                {
                    SkillId = dsaSkill.Id,
                    Title = "Valid Parentheses",
                    Slug = "valid-parentheses",
                    Difficulty = DifficultyLevel.Beginner,
                    Description = "Given a string `s` containing just the characters `(`, `)`, `{`, `}`, `[` and `]`, determine if the input string is valid. Print `true` or `false`.",
                    Constraints = "1 <= s.length <= 10^4\ns consists of parentheses only '()[]{}'.",
                    ExamplesJson = "[{\"input\":\"s = ()[]{}\",\"output\":\"true\"},{\"input\":\"s = (]\",\"output\":\"false\"}]",
                    TestCasesJson = "[{\"input\":\"()[]{}\",\"expected\":\"true\"},{\"input\":\"(]\",\"expected\":\"false\"},{\"input\":\"([{}])\",\"expected\":\"true\"}]",
                    StarterCodeJson = "{\"javascript\":\"const fs = require('fs');\\nconst s = fs.readFileSync(0, 'utf-8').trim();\\nconst stack = [];\\nconst map = { ')': '(', '}': '{', ']': '[' };\\nlet valid = true;\\nfor (const ch of s) {\\n  if (ch === '(' || ch === '{' || ch === '[') stack.push(ch);\\n  else if (stack.pop() !== map[ch]) { valid = false; break; }\\n}\\nconsole.log(valid && stack.length === 0 ? 'true' : 'false');\",\"python\":\"import sys\\ns = sys.stdin.read().strip()\\nstack = []\\npairs = {')':'(', '}':'{', ']':'['}\\nvalid = True\\nfor ch in s:\\n    if ch in '({[': stack.append(ch)\\n    elif not stack or stack.pop() != pairs[ch]:\\n        valid = False\\n        break\\nprint('true' if valid and not stack else 'false')\"}",
                    TimeLimitMs = 3000,
                    MemoryLimitMb = 128
                },
                new()
                {
                    SkillId = dsaSkill.Id,
                    Title = "Binary Search",
                    Slug = "binary-search",
                    Difficulty = DifficultyLevel.Intermediate,
                    Description = "Given a sorted array of integers `nums` and a `target`, return the 0-based index of `target` if found, or `-1` otherwise.",
                    Constraints = "1 <= nums.length <= 10^4\nAll integers in nums are unique and sorted in ascending order.",
                    ExamplesJson = "[{\"input\":\"nums = [-1,0,3,5,9,12], target = 9\",\"output\":\"4\"}]",
                    TestCasesJson = "[{\"input\":\"-1 0 3 5 9 12\\n9\",\"expected\":\"4\"},{\"input\":\"-1 0 3 5 9 12\\n2\",\"expected\":\"-1\"}]",
                    StarterCodeJson = "{\"javascript\":\"const fs = require('fs');\\nconst lines = fs.readFileSync(0, 'utf-8').trim().split(/\\\\r?\\\\n/);\\nconst nums = lines[0].split(' ').map(Number);\\nconst target = Number(lines[1]);\\nlet l = 0, r = nums.length - 1, ans = -1;\\nwhile (l <= r) {\\n  const m = (l + r) >> 1;\\n  if (nums[m] === target) { ans = m; break; }\\n  if (nums[m] < target) l = m + 1; else r = m - 1;\\n}\\nconsole.log(ans);\",\"python\":\"import sys\\nlines = sys.stdin.read().strip().splitlines()\\nnums = list(map(int, lines[0].split()))\\ntarget = int(lines[1])\\nl, r, ans = 0, len(nums) - 1, -1\\nwhile l <= r:\\n    m = (l + r) // 2\\n    if nums[m] == target: ans = m; break\\n    if nums[m] < target: l = m + 1\\n    else: r = m - 1\\nprint(ans)\"}",
                    TimeLimitMs = 3000,
                    MemoryLimitMb = 128
                }
            };

            db.CodingProblems.AddRange(problems);
            await db.SaveChangesAsync();

            // 6. Seed Courses, Modules & Lessons
            var courses = new List<Course>
            {
                new()
                {
                    SkillCategoryId = catBack.Id,
                    InstructorId = instructorUser.Id,
                    Title = "ASP.NET Core 10 Clean Architecture & Web APIs",
                    Slug = "aspnet-core-clean-architecture",
                    Summary = "Build production-grade REST APIs with EF Core, Identity, JWT, and Swagger.",
                    Description = "Master enterprise backend engineering in .NET 10. Cover layered architecture, Entity Framework Core migrations, JWT refresh token rotation, rate limiting, and clean error handling.",
                    Difficulty = DifficultyLevel.Intermediate,
                    EstimatedHours = 12,
                    IsPublished = true,
                    PassingScore = 75,
                    Modules = new List<CourseModule>
                    {
                        new()
                        {
                            Title = "Module 1: Clean Architecture & Domain Modeling",
                            Description = "Separate Domain, Application, Infrastructure, and API layers.",
                            OrderIndex = 1,
                            Lessons = new List<Lesson>
                            {
                                new() { Title = "Designing Domain Entities & Value Objects", Content = "Learn how to model rich domain entities with encapsulation, base audit fields, and soft-delete patterns.", DurationMinutes = 25, OrderIndex = 1, VideoUrl = "https://www.youtube.com/embed/dQw4w9WgXcQ" },
                                new() { Title = "Configuring EF Core Code-First & SQL Server", Content = "Configure Fluent API relationships, unique indexes, and global query filters in DbContext.", DurationMinutes = 30, OrderIndex = 2 }
                            }
                        },
                        new()
                        {
                            Title = "Module 2: JWT Authentication & Role Authorization",
                            Description = "Implement ASP.NET Identity with short-lived JWTs and refresh tokens.",
                            OrderIndex = 2,
                            Lessons = new List<Lesson>
                            {
                                new() { Title = "JWT Token Generation & Refresh Rotation", Content = "Understand claims-based identity, signing keys, and secure refresh token storage.", DurationMinutes = 35, OrderIndex = 1 },
                                new() { Title = "Role-Based Policies & Rate Limiting", Content = "Protect endpoints with [Authorize(Roles = ...)] and ASP.NET Core fixed-window rate limiters.", DurationMinutes = 20, OrderIndex = 2 }
                            }
                        }
                    }
                },
                new()
                {
                    SkillCategoryId = catFront.Id,
                    InstructorId = instructorUser.Id,
                    Title = "Next.js App Router & Modern React Engineering",
                    Slug = "nextjs-app-router-mastery",
                    Summary = "Architect fast, type-safe SaaS frontends with Next.js, TypeScript, and Tailwind CSS.",
                    Description = "Deep dive into Server & Client Components, form validation with React Hook Form + Zod, data visualization with Recharts, and accessible UI systems.",
                    Difficulty = DifficultyLevel.Intermediate,
                    EstimatedHours = 10,
                    IsPublished = true,
                    PassingScore = 75,
                    Modules = new List<CourseModule>
                    {
                        new()
                        {
                            Title = "Module 1: App Router & Type-Safe Forms",
                            Description = "Structure layouts, nested routes, and Zod-validated forms.",
                            OrderIndex = 1,
                            Lessons = new List<Lesson>
                            {
                                new() { Title = "Layouts, Loading States & Error Boundaries", Content = "Build resilient Next.js App Router pages with skeleton loaders and clean error states.", DurationMinutes = 25, OrderIndex = 1 },
                                new() { Title = "React Hook Form + Zod Schema Validation", Content = "Create reusable form schemas that match backend DTO validation rules.", DurationMinutes = 30, OrderIndex = 2 }
                            }
                        }
                    }
                },
                new()
                {
                    SkillCategoryId = catDb.Id,
                    InstructorId = instructorUser.Id,
                    Title = "SQL Server Performance Tuning & T-SQL",
                    Slug = "sql-server-performance-tuning",
                    Summary = "Write high-throughput queries, design optimal indexes, and read execution plans.",
                    Description = "Learn clustered vs non-clustered indexes, covering indexes, SARGable predicates, transaction isolation levels, and deadlock prevention.",
                    Difficulty = DifficultyLevel.Beginner,
                    EstimatedHours = 8,
                    IsPublished = true,
                    PassingScore = 70,
                    Modules = new List<CourseModule>
                    {
                        new()
                        {
                            Title = "Module 1: Indexing & Execution Plans",
                            Description = "Understand B-Tree internals and index seek vs scan.",
                            OrderIndex = 1,
                            Lessons = new List<Lesson>
                            {
                                new() { Title = "Clustered vs Non-Clustered Indexes", Content = "Choose the right clustering key and design composite non-clustered indexes.", DurationMinutes = 25, OrderIndex = 1 },
                                new() { Title = "Writing SARGable Queries", Content = "Avoid implicit conversions and leading wildcards that disable index seeks.", DurationMinutes = 20, OrderIndex = 2 }
                            }
                        }
                    }
                }
            };

            db.Courses.AddRange(courses);
            await db.SaveChangesAsync();

            // 7. Seed initial student enrollment, notification, and roadmap so student dashboard is immediately informative
            var firstCourse = courses[0];
            var enrollment = new CourseEnrollment
            {
                UserId = studentUser.Id,
                CourseId = firstCourse.Id,
                ProgressPercentage = 25
            };
            db.CourseEnrollments.Add(enrollment);
            await db.SaveChangesAsync();

            var firstLesson = firstCourse.Modules.First().Lessons.First();
            db.LearningProgress.Add(new LearningProgress
            {
                UserId = studentUser.Id,
                EnrollmentId = enrollment.Id,
                LessonId = firstLesson.Id,
                IsCompleted = true,
                CompletedAt = DateTime.UtcNow.AddDays(-1),
                TimeSpentMinutes = 25
            });

            var roadmap = new LearningRoadmap
            {
                UserId = studentUser.Id,
                CareerGoal = "ASP.NET Full Stack Developer",
                CurrentLevel = DifficultyLevel.Intermediate,
                DailyMinutes = 60,
                LearningPreference = "Hands-on Projects & Practice",
                Summary = "8-week personalized roadmap focusing on ASP.NET Core Web APIs, SQL Server indexing, and Next.js App Router.",
                EstimatedWeeks = 8,
                IsActive = true,
                Items = new List<RoadmapItem>
                {
                    new() { Title = "C# & Async Programming Mastery", TopicsJson = "[\"Async/Await\",\"LINQ\",\"Dependency Injection\"]", SubtopicsJson = "[\"Task vs ValueTask\",\"Deferred Execution\",\"Scoped vs Transient\"]", EstimatedDurationHours = 8, Difficulty = DifficultyLevel.Intermediate, Status = RoadmapItemStatus.Completed, OrderIndex = 1, PracticeQuestionsJson = "[\"Explain ConfigureAwait(false)\",\"How does IQueryable differ from IEnumerable?\"]", ResourcesJson = "[\"Microsoft Learn: C# Async\",\"Qyntra C# Assessment\"]" },
                    new() { Title = "ASP.NET Core Web API & EF Core", TopicsJson = "[\"REST Conventions\",\"EF Core Migrations\",\"JWT Auth\"]", SubtopicsJson = "[\"Middleware Pipeline\",\"AsNoTracking\",\"Refresh Token Rotation\"]", EstimatedDurationHours = 12, Difficulty = DifficultyLevel.Intermediate, Status = RoadmapItemStatus.InProgress, OrderIndex = 2, PracticeQuestionsJson = "[\"Design a global exception handler\",\"Implement role-based authorization\"]", ResourcesJson = "[\"ASP.NET Core 10 Clean Architecture Course\"]" },
                    new() { Title = "Next.js & TypeScript Frontend", TopicsJson = "[\"App Router\",\"React Hooks\",\"Zod Validation\"]", SubtopicsJson = "[\"Client vs Server Components\",\"Recharts Dashboards\",\"Tailwind Design Tokens\"]", EstimatedDurationHours = 10, Difficulty = DifficultyLevel.Intermediate, Status = RoadmapItemStatus.NotStarted, OrderIndex = 3, PracticeQuestionsJson = "[\"Build a multi-step assessment timer\"]", ResourcesJson = "[\"Next.js App Router Mastery Course\"]" }
                }
            };
            db.LearningRoadmaps.Add(roadmap);

            db.Notifications.AddRange(
                new Notification { UserId = studentUser.Id, Type = NotificationType.NewAIRecommendation, Title = "Welcome to QYNTRA AI", Message = "Your personalized ASP.NET Full Stack Developer roadmap is ready. Start with your first skill assessment!", ActionUrl = "/dashboard/assessments" },
                new Notification { UserId = studentUser.Id, Type = NotificationType.NewCourseAvailable, Title = "New Course Published", Message = "ASP.NET Core 10 Clean Architecture & Web APIs is now available for enrollment.", ActionUrl = "/dashboard/courses" }
            );

            await db.SaveChangesAsync();
        }

        // Ensure all 28 skills have at least one curated assessment
        var allSkills = await db.Skills.ToListAsync();
        var existingSkillIds = (await db.Assessments.Select(a => a.SkillId).Distinct().ToListAsync()).ToHashSet();
        var missingSkills = allSkills.Where(s => !existingSkillIds.Contains(s.Id)).ToList();
        if (missingSkills.Count > 0)
        {
            var newAssessments = SkillAssessmentSeedData.BuildAllSkillAssessments(missingSkills);
            if (newAssessments.Count > 0)
            {
                db.Assessments.AddRange(newAssessments);
                await db.SaveChangesAsync();
            }
        }

        // Ensure additional Coding Problems exist across algorithms & strings
        var algoSkill = allSkills.FirstOrDefault(s => s.Slug == "algorithms") ?? allSkills.FirstOrDefault();
        if (algoSkill != null && !await db.CodingProblems.AnyAsync(p => p.Slug == "maximum-subarray"))
        {
            db.CodingProblems.AddRange(
                new CodingProblem
                {
                    SkillId = algoSkill.Id,
                    Title = "Maximum Subarray",
                    Slug = "maximum-subarray",
                    Difficulty = DifficultyLevel.Intermediate,
                    Description = "Given an integer array `nums`, find the contiguous subarray (containing at least one number) which has the largest sum and print its sum.",
                    Constraints = "1 <= nums.length <= 10^5\n-10^4 <= nums[i] <= 10^4",
                    ExamplesJson = "[{\"input\":\"nums = [-2,1,-3,4,-1,2,1,-5,4]\",\"output\":\"6\"}]",
                    TestCasesJson = "[{\"input\":\"-2 1 -3 4 -1 2 1 -5 4\",\"expected\":\"6\"},{\"input\":\"1\",\"expected\":\"1\"},{\"input\":\"5 4 -1 7 8\",\"expected\":\"23\"}]",
                    StarterCodeJson = "{\"javascript\":\"const fs = require('fs');\\nconst nums = fs.readFileSync(0, 'utf-8').trim().split(/\\\\s+/).map(Number);\\nlet cur = nums[0], best = nums[0];\\nfor (let i = 1; i < nums.length; i++) { cur = Math.max(nums[i], cur + nums[i]); best = Math.max(best, cur); }\\nconsole.log(best);\",\"python\":\"import sys\\nnums = list(map(int, sys.stdin.read().split()))\\ncur = best = nums[0]\\nfor x in nums[1:]:\\n    cur = max(x, cur + x)\\n    best = max(best, cur)\\nprint(best)\",\"csharp\":\"using System;\\nusing System.Linq;\\nclass Program {\\n  static void Main() {\\n    var nums = Console.ReadLine()!.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();\\n    int cur = nums[0], best = nums[0];\\n    for (int i = 1; i < nums.Length; i++) { cur = Math.Max(nums[i], cur + nums[i]); best = Math.Max(best, cur); }\\n    Console.WriteLine(best);\\n  }\\n}\"}",
                    TimeLimitMs = 3000,
                    MemoryLimitMb = 128
                },
                new CodingProblem
                {
                    SkillId = algoSkill.Id,
                    Title = "Palindrome Number",
                    Slug = "palindrome-number",
                    Difficulty = DifficultyLevel.Beginner,
                    Description = "Given an integer `x`, print `true` if `x` is a palindrome, and `false` otherwise.",
                    Constraints = "-2^31 <= x <= 2^31 - 1",
                    ExamplesJson = "[{\"input\":\"x = 121\",\"output\":\"true\"},{\"input\":\"x = -121\",\"output\":\"false\"}]",
                    TestCasesJson = "[{\"input\":\"121\",\"expected\":\"true\"},{\"input\":\"-121\",\"expected\":\"false\"},{\"input\":\"10\",\"expected\":\"false\"}]",
                    StarterCodeJson = "{\"javascript\":\"const fs = require('fs');\\nconst s = fs.readFileSync(0, 'utf-8').trim();\\nconsole.log(s === s.split('').reverse().join('') ? 'true' : 'false');\",\"python\":\"import sys\\ns = sys.stdin.read().strip()\\nprint('true' if s == s[::-1] else 'false')\",\"csharp\":\"using System;\\nclass Program {\\n  static void Main() {\\n    var s = Console.ReadLine()!.Trim();\\n    var arr = s.ToCharArray(); Array.Reverse(arr);\\n    Console.WriteLine(s == new string(arr) ? \\\"true\\\" : \\\"false\\\");\\n  }\\n}\"}",
                    TimeLimitMs = 3000,
                    MemoryLimitMb = 128
                },
                new CodingProblem
                {
                    SkillId = algoSkill.Id,
                    Title = "Climbing Stairs",
                    Slug = "climbing-stairs",
                    Difficulty = DifficultyLevel.Beginner,
                    Description = "You are climbing a staircase. It takes `n` steps to reach the top. Each time you can either climb 1 or 2 steps. Print how many distinct ways you can climb to the top.",
                    Constraints = "1 <= n <= 45",
                    ExamplesJson = "[{\"input\":\"n = 3\",\"output\":\"3\"}]",
                    TestCasesJson = "[{\"input\":\"2\",\"expected\":\"2\"},{\"input\":\"3\",\"expected\":\"3\"},{\"input\":\"5\",\"expected\":\"8\"}]",
                    StarterCodeJson = "{\"javascript\":\"const fs = require('fs');\\nconst n = Number(fs.readFileSync(0, 'utf-8').trim());\\nlet a = 1, b = 1;\\nfor (let i = 2; i <= n; i++) { [a, b] = [b, a + b]; }\\nconsole.log(b);\",\"python\":\"import sys\\nn = int(sys.stdin.read().strip())\\na, b = 1, 1\\nfor _ in range(2, n + 1): a, b = b, a + b\\nprint(b)\",\"csharp\":\"using System;\\nclass Program {\\n  static void Main() {\\n    int n = int.Parse(Console.ReadLine()!.Trim());\\n    int a = 1, b = 1;\\n    for (int i = 2; i <= n; i++) { int t = a + b; a = b; b = t; }\\n    Console.WriteLine(b);\\n  }\\n}\"}",
                    TimeLimitMs = 3000,
                    MemoryLimitMb = 128
                }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        QyntraDbContext db,
        string email,
        string fullName,
        string password,
        string role,
        string bio,
        string currentRole,
        string targetRole)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true,
                IsActive = true
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Failed to seed user {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
            await userManager.AddToRoleAsync(user, role);

            db.UserProfiles.Add(new UserProfile
            {
                UserId = user.Id,
                Bio = bio,
                CurrentRole = currentRole,
                TargetRole = targetRole,
                ExperienceLevel = role == "Student" ? "Beginner-Intermediate" : "Senior",
                DailyLearningMinutes = 60,
                LearningStreak = role == "Student" ? 4 : 12,
                TotalLearningMinutes = role == "Student" ? 240 : 1200,
                LastActivityDate = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        return user;
    }

    private static Assessment CreateAssessment(
        Guid skillId,
        string title,
        string description,
        DifficultyLevel difficulty,
        int durationMinutes,
        IEnumerable<(string Text, QuestionType Type, string Topic, string Explanation, (string OptionText, bool IsCorrect)[] Options, string? ShortAnswer)> questions)
    {
        var assessment = new Assessment
        {
            SkillId = skillId,
            Title = title,
            Description = description,
            Difficulty = difficulty,
            DurationMinutes = durationMinutes,
            PassingPercentage = 70,
            IsAIGenerated = false,
            IsPublished = true
        };

        int qIdx = 1;
        foreach (var q in questions)
        {
            var question = new AssessmentQuestion
            {
                QuestionText = q.Text,
                QuestionType = q.Type,
                Difficulty = difficulty,
                Topic = q.Topic,
                Explanation = q.Explanation,
                CorrectShortAnswer = q.ShortAnswer,
                OrderIndex = qIdx++,
                Points = 1
            };

            int oIdx = 1;
            foreach (var opt in q.Options)
            {
                question.Options.Add(new QuestionOption
                {
                    OptionText = opt.OptionText,
                    IsCorrect = opt.IsCorrect,
                    OrderIndex = oIdx++
                });
            }

            assessment.Questions.Add(question);
        }

        return assessment;
    }
}
