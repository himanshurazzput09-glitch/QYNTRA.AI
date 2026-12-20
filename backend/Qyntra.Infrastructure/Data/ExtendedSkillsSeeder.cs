using Microsoft.EntityFrameworkCore;
using Qyntra.Domain.Entities;
using Qyntra.Domain.Enums;

namespace Qyntra.Infrastructure.Data;

public static class ExtendedSkillsSeeder
{
    public static async Task SeedAsync(QyntraDbContext db)
    {
        if (!await db.SkillCategories.AnyAsync(c => c.Slug == "data-analytics"))
        {
            await SeedTechExtensionsAsync(db);
        }

        if (!await db.SkillCategories.AnyAsync(c => c.Slug == "hr-management"))
        {
            await SeedUniversalCareersAsync(db);
        }
    }

    private static async Task SeedTechExtensionsAsync(QyntraDbContext db)
    {

        var catData = new SkillCategory { Name = "Data Analytics & BI", Slug = "data-analytics", Description = "Data cleaning, SQL analytics, Power BI, Tableau, Excel, and statistics.", DisplayOrder = 6 };
        var catAi = new SkillCategory { Name = "Artificial Intelligence & ML", Slug = "ai-ml", Description = "AI systems, Machine Learning, Deep Learning, LLMs, and Prompt Engineering.", DisplayOrder = 7 };
        var catCloud = new SkillCategory { Name = "Cloud & DevOps", Slug = "cloud-devops", Description = "AWS, Azure, Docker, Kubernetes, Linux, and CI/CD pipelines.", DisplayOrder = 8 };
        var catSec = new SkillCategory { Name = "Cybersecurity & QA", Slug = "cybersecurity-qa", Description = "Network security, ethical hacking, OWASP, and test automation.", DisplayOrder = 9 };
        var catMobile = new SkillCategory { Name = "Mobile & UI/UX Design", Slug = "mobile-design", Description = "Flutter, React Native, Figma, and user experience design.", DisplayOrder = 10 };

        db.SkillCategories.AddRange(catData, catAi, catCloud, catSec, catMobile);
        await db.SaveChangesAsync();

        var newSkills = new List<Skill>
        {
            new() { SkillCategoryId = catData.Id, Name = "Data Analysis", Slug = "data-analysis", Description = "Exploratory data analysis, KPIs, cleaning, and business insights.", IsPopular = true },
            new() { SkillCategoryId = catData.Id, Name = "Power BI", Slug = "power-bi", Description = "DAX measures, Power Query, star schema, and interactive dashboards.", IsPopular = true },
            new() { SkillCategoryId = catData.Id, Name = "Tableau", Slug = "tableau", Description = "Calculated fields, LOD expressions, and visual storytelling.", IsPopular = false },
            new() { SkillCategoryId = catData.Id, Name = "Excel & Spreadsheets", Slug = "excel", Description = "Pivot tables, XLOOKUP, Power Query, and financial modeling.", IsPopular = true },
            new() { SkillCategoryId = catData.Id, Name = "Statistics & Probability", Slug = "statistics", Description = "Hypothesis testing, distributions, regression, and A/B testing.", IsPopular = false },

            new() { SkillCategoryId = catAi.Id, Name = "Artificial Intelligence", Slug = "artificial-intelligence", Description = "Search, reasoning, AI agents, and intelligent automation.", IsPopular = true },
            new() { SkillCategoryId = catAi.Id, Name = "Machine Learning", Slug = "machine-learning", Description = "Supervised/unsupervised learning, feature engineering, and evaluation.", IsPopular = true },
            new() { SkillCategoryId = catAi.Id, Name = "Deep Learning", Slug = "deep-learning", Description = "Neural networks, backpropagation, CNNs, and transformers.", IsPopular = false },
            new() { SkillCategoryId = catAi.Id, Name = "Generative AI & LLMs", Slug = "generative-ai", Description = "RAG, embeddings, fine-tuning, vector databases, and safety.", IsPopular = true },
            new() { SkillCategoryId = catAi.Id, Name = "Prompt Engineering", Slug = "prompt-engineering", Description = "Zero-shot, few-shot, chain-of-thought, and structured outputs.", IsPopular = true },

            new() { SkillCategoryId = catCloud.Id, Name = "AWS Cloud", Slug = "aws", Description = "EC2, S3, Lambda, IAM, VPC, and serverless cloud architecture.", IsPopular = true },
            new() { SkillCategoryId = catCloud.Id, Name = "Microsoft Azure", Slug = "azure", Description = "App Service, Azure Functions, AKS, and Entra ID.", IsPopular = false },
            new() { SkillCategoryId = catCloud.Id, Name = "Docker & Kubernetes", Slug = "docker-kubernetes", Description = "Containerization, multi-stage builds, pods, and orchestration.", IsPopular = true },
            new() { SkillCategoryId = catCloud.Id, Name = "DevOps & CI/CD", Slug = "devops", Description = "GitHub Actions, Terraform, monitoring, and automated deployments.", IsPopular = false },

            new() { SkillCategoryId = catSec.Id, Name = "Cybersecurity", Slug = "cybersecurity", Description = "OWASP Top 10, IAM, encryption, threat modeling, and SOC.", IsPopular = true },
            new() { SkillCategoryId = catSec.Id, Name = "Software Testing & QA", Slug = "software-testing", Description = "Test plans, Playwright, Selenium, API testing, and regression.", IsPopular = false },

            new() { SkillCategoryId = catMobile.Id, Name = "Flutter", Slug = "flutter", Description = "Cross-platform Dart UI, state management, and native integrations.", IsPopular = false },
            new() { SkillCategoryId = catMobile.Id, Name = "UI/UX Design & Figma", Slug = "ui-ux-design", Description = "Wireframing, design systems, auto-layout, and usability testing.", IsPopular = true },
        };

        db.Skills.AddRange(newSkills);
        await db.SaveChangesAsync();

        var specs = new Dictionary<string, (string Title, string Desc, DifficultyLevel Diff, (string Q, QuestionType T, string Topic, string Exp, (string Opt, bool Ok)[] Opts, string? Short)[] Questions)>
        {
            ["data-analysis"] = ("Data Analysis & Business Insights", "Data cleaning, EDA, KPIs, and statistical reasoning.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which metric is least affected by extreme outliers in a skewed salary dataset?", QuestionType.MultipleChoice, "Descriptive Statistics", "The median is robust to extreme outliers, unlike the mean.", new[] { ("Median", true), ("Arithmetic Mean", false), ("Range", false), ("Standard Deviation", false) }, null),
                ("Data cleaning and handling missing values typically consume a significant portion of an analyst's workflow.", QuestionType.TrueFalse, "Data Cleaning", "Real-world datasets frequently contain nulls, duplicates, and inconsistent formats.", new[] { ("True", true), ("False", false) }, null),
                ("What does EDA stand for in Data Analysis?", QuestionType.ShortAnswer, "EDA", "Exploratory Data Analysis summarizes main characteristics and patterns before modeling.", Array.Empty<(string, bool)>(), "Exploratory Data Analysis")
            }),
            ["power-bi"] = ("Power BI, DAX & Data Modeling", "Star schema, Power Query, and DAX measures.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which schema design is Microsoft's recommended best practice for Power BI data models?", QuestionType.MultipleChoice, "Data Modeling", "Star schema separates fact tables from dimension tables for optimal DAX performance.", new[] { ("Star Schema", true), ("Single Flat Table", false), ("Many-to-Many Mesh", false), ("NoSQL Document Tree", false) }, null),
                ("DAX calculated measures are evaluated dynamically based on the current filter context.", QuestionType.TrueFalse, "DAX", "Measures recalculate on the fly as slicers and visuals filter the data.", new[] { ("True", true), ("False", false) }, null),
                ("Which DAX function modifies filter context in a measure calculation?", QuestionType.ShortAnswer, "DAX", "`CALCULATE()` evaluates an expression under modified filter contexts.", Array.Empty<(string, bool)>(), "CALCULATE")
            }),
            ["tableau"] = ("Tableau Visual Analytics & LOD", "Calculated fields, Level of Detail, and dashboards.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which Tableau expression computes aggregations independent of the viz level of detail?", QuestionType.MultipleChoice, "LOD Expressions", "FIXED LOD expressions compute values at the specified dimensions regardless of view filters.", new[] { ("FIXED LOD", true), ("Quick Table Calc", false), ("Tooltip Filter", false), ("Page Shelf", false) }, null),
                ("A blue pill in Tableau represents a discrete field, while a green pill represents a continuous field.", QuestionType.TrueFalse, "Data Types", "Blue = discrete (headers), Green = continuous (axes).", new[] { ("True", true), ("False", false) }, null)
            }),
            ["excel"] = ("Excel Analytics, Pivot Tables & XLOOKUP", "Formulas, PivotTables, and data validation.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which modern Excel function replaces VLOOKUP and searches both left and right columns?", QuestionType.MultipleChoice, "Lookup Functions", "`XLOOKUP` supports bidirectional lookups and built-in not-found fallbacks.", new[] { ("XLOOKUP", true), ("SUMIF", false), ("CONCAT", false), ("LEN", false) }, null),
                ("PivotTables can summarize thousands of rows without writing manual formulas.", QuestionType.TrueFalse, "PivotTables", "PivotTables aggregate, group, and slice tabular data interactively.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["statistics"] = ("Statistics, Probability & A/B Testing", "Hypothesis testing, p-values, and regression.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("In hypothesis testing, if p-value < 0.05 (at alpha = 0.05), what do we conclude?", QuestionType.MultipleChoice, "Hypothesis Testing", "A p-value below alpha provides statistical evidence to reject the null hypothesis.", new[] { ("Reject the null hypothesis", true), ("Accept the null hypothesis", false), ("Increase sample noise", false), ("Data is corrupted", false) }, null),
                ("Correlation between two variables always implies causation.", QuestionType.TrueFalse, "Causality", "Correlation alone does not establish cause-and-effect.", new[] { ("True", false), ("False", true) }, null)
            }),
            ["artificial-intelligence"] = ("Artificial Intelligence Foundations", "Intelligent agents, search, reasoning, and real-world AI.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which component allows an AI agent to interact with external APIs, databases, and calculators?", QuestionType.MultipleChoice, "AI Agents", "Tool calling / function calling lets AI models invoke external tools reliably.", new[] { ("Tool / Function Calling", true), ("JPEG Compression", false), ("CSS Grid", false), ("BIOS Firmware", false) }, null),
                ("Evaluating AI outputs against ground-truth benchmarks is essential before production deployment.", QuestionType.TrueFalse, "AI Evals", "Systematic evals catch hallucinations, regressions, and edge-case failures.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["machine-learning"] = ("Machine Learning & Model Evaluation", "Supervised learning, overfitting, and metrics.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which technique prevents overfitting by testing model performance across K subsets of data?", QuestionType.MultipleChoice, "Validation", "K-Fold Cross-Validation evaluates generalization across multiple splits.", new[] { ("K-Fold Cross-Validation", true), ("Removing the test set", false), ("Increasing learning rate to 10", false), ("Duplicating training rows", false) }, null),
                ("Accuracy is always the best metric for a highly imbalanced fraud dataset (0.1% fraud).", QuestionType.TrueFalse, "Metrics", "Precision, Recall, F1, and PR-AUC are far better than raw accuracy on imbalanced data.", new[] { ("True", false), ("False", true) }, null),
                ("What is overfitting in Machine Learning?", QuestionType.ShortAnswer, "Generalization", "When a model memorizes training noise and performs poorly on unseen test data.", Array.Empty<(string, bool)>(), "High training accuracy but poor generalization on unseen data")
            }),
            ["deep-learning"] = ("Deep Learning & Neural Networks", "Backpropagation, activations, CNNs, and transformers.", DifficultyLevel.Advanced, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which mechanism enables Transformer models to weigh relationships between all tokens in parallel?", QuestionType.MultipleChoice, "Transformers", "Self-Attention computes pairwise token relevance across a sequence.", new[] { ("Self-Attention", true), ("K-Means Clustering", false), ("Bubble Sort", false), ("Linear Regression", false) }, null),
                ("ReLU (Rectified Linear Unit) helps mitigate vanishing gradients compared to Sigmoid.", QuestionType.TrueFalse, "Activations", "ReLU maintains gradient flow for positive activations.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["generative-ai"] = ("Generative AI, RAG & LLMs", "Embeddings, vector search, RAG, and grounding.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("What is the primary purpose of RAG (Retrieval-Augmented Generation)?", QuestionType.MultipleChoice, "RAG", "RAG retrieves relevant external documents so the LLM generates grounded, up-to-date answers.", new[] { ("Ground LLM responses in retrieved private/fresh data", true), ("Replace SQL databases with CSS", false), ("Increase image resolution", false), ("Disable tokenization", false) }, null),
                ("Vector embeddings represent text meaning numerically so semantic similarity can be searched.", QuestionType.TrueFalse, "Embeddings", "Cosine similarity over embeddings finds semantically related chunks.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["prompt-engineering"] = ("Prompt Engineering & Structured Outputs", "Few-shot prompting, chain-of-thought, and JSON schemas.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which prompting technique provides 2–5 input/output examples inside the prompt to guide format?", QuestionType.MultipleChoice, "Prompting", "Few-shot prompting demonstrates the exact pattern expected from the model.", new[] { ("Few-Shot Prompting", true), ("Zero-Byte Hashing", false), ("Port Forwarding", false), ("Minification", false) }, null),
                ("Specifying a JSON schema reduces parsing errors in downstream API integrations.", QuestionType.TrueFalse, "Structured Output", "Structured JSON output ensures deterministic schema compliance.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["aws"] = ("AWS Cloud Architecture", "EC2, S3, IAM, Lambda, and VPC fundamentals.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which AWS service provides serverless event-driven compute without managing servers?", QuestionType.MultipleChoice, "Serverless", "AWS Lambda runs code in response to events and scales automatically.", new[] { ("AWS Lambda", true), ("Amazon S3", false), ("Amazon Route 53", false), ("AWS CloudTrail", false) }, null),
                ("IAM follows the Principle of Least Privilege by granting only required permissions.", QuestionType.TrueFalse, "Security", "Least privilege minimizes blast radius if credentials are compromised.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["azure"] = ("Microsoft Azure Cloud & Services", "App Service, Azure Functions, and Entra ID.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which Azure service is used for managed Kubernetes container orchestration?", QuestionType.MultipleChoice, "Containers", "Azure Kubernetes Service (AKS) manages Kubernetes control planes.", new[] { ("AKS (Azure Kubernetes Service)", true), ("Azure Blob Storage", false), ("Azure DNS", false), ("Azure Key Vault", false) }, null),
                ("Azure Key Vault securely stores secrets, API keys, and TLS certificates.", QuestionType.TrueFalse, "Security", "Key Vault centralizes secret management with RBAC and audit logs.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["docker-kubernetes"] = ("Docker & Kubernetes Engineering", "Dockerfiles, multi-stage builds, pods, and services.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("What is the smallest deployable computing unit in Kubernetes?", QuestionType.MultipleChoice, "Kubernetes", "A Pod wraps one or more tightly coupled containers.", new[] { ("Pod", true), ("Dockerfile", false), ("Registry", false), ("Ingress", false) }, null),
                ("Multi-stage Docker builds help reduce final production image size by excluding build SDKs.", QuestionType.TrueFalse, "Docker", "Only runtime artifacts are copied to the final slim image.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["devops"] = ("DevOps, CI/CD & Observability", "Automated pipelines, IaC, and zero-downtime deploys.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("What does IaC stand for in modern DevOps?", QuestionType.MultipleChoice, "Infrastructure", "Infrastructure as Code (e.g. Terraform/Bicep) versions cloud infra in Git.", new[] { ("Infrastructure as Code", true), ("Internet as Cache", false), ("Internal API Compiler", false), ("Inline Async Call", false) }, null),
                ("Continuous Integration automatically builds and tests code on every pull request.", QuestionType.TrueFalse, "CI/CD", "CI catches integration bugs early before merging.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["cybersecurity"] = ("Cybersecurity & OWASP Defense", "Authentication, XSS/SQLi prevention, and encryption.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which defense best prevents SQL Injection in backend APIs?", QuestionType.MultipleChoice, "OWASP", "Parameterized queries / ORM bindings separate SQL commands from user data.", new[] { ("Parameterized Queries / Prepared Statements", true), ("Hiding input fields with CSS", false), ("Using HTTP instead of HTTPS", false), ("Base64 encoding passwords", false) }, null),
                ("Passwords should be stored using a strong adaptive hash (e.g., PBKDF2, bcrypt, Argon2) rather than plain SHA-256.", QuestionType.TrueFalse, "Cryptography", "Slow salted password hashes resist brute-force cracking.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["software-testing"] = ("Software Testing & QA Automation", "Unit, integration, and E2E testing with Playwright.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which testing layer verifies that multiple modules and a real database work together?", QuestionType.MultipleChoice, "Test Pyramid", "Integration tests validate real interactions across boundaries.", new[] { ("Integration Testing", true), ("Static Linting", false), ("CSS Minification", false), ("DNS Lookup", false) }, null),
                ("Regression testing ensures new code changes do not break existing working features.", QuestionType.TrueFalse, "QA", "Automated regression suites protect existing functionality.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["flutter"] = ("Flutter & Cross-Platform Mobile", "Widgets, Dart async, and state management.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("In Flutter, which widget type maintains mutable internal state across rebuilds?", QuestionType.MultipleChoice, "Widgets", "`StatefulWidget` pairs with a `State` object that persists across rebuilds.", new[] { ("StatefulWidget", true), ("StatelessWidget", false), ("SizedBox", false), ("Padding", false) }, null),
                ("Flutter compiles Dart code ahead-of-time (AOT) to native ARM machine code for release builds.", QuestionType.TrueFalse, "Architecture", "AOT compilation delivers fast startup and 60/120fps performance.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["ui-ux-design"] = ("UI/UX Design, Figma & Accessibility", "Design systems, hierarchy, contrast, and prototyping.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("What is the WCAG AA minimum contrast ratio for normal body text?", QuestionType.MultipleChoice, "Accessibility", "WCAG AA requires at least 4.5:1 contrast ratio for normal text.", new[] { ("4.5:1", true), ("1.2:1", false), ("2.0:1", false), ("100:1", false) }, null),
                ("Wireframing focuses on layout and user flow before high-fidelity visual styling.", QuestionType.TrueFalse, "Design Process", "Low-fidelity wireframes validate structure quickly.", new[] { ("True", true), ("False", false) }, null)
            })
        };

        foreach (var skill in newSkills)
        {
            if (!specs.TryGetValue(skill.Slug, out var spec)) continue;
            var assessment = new Assessment
            {
                SkillId = skill.Id,
                Title = spec.Title,
                Description = spec.Desc,
                Difficulty = spec.Diff,
                DurationMinutes = 15,
                PassingPercentage = 60,
                IsAIGenerated = false,
                IsPublished = true
            };
            int order = 1;
            foreach (var q in spec.Questions)
            {
                var aq = new AssessmentQuestion
                {
                    QuestionText = q.Q,
                    QuestionType = q.T,
                    Topic = q.Topic,
                    Explanation = q.Exp,
                    CorrectShortAnswer = q.Short,
                    OrderIndex = order++
                };
                foreach (var opt in q.Opts)
                {
                    aq.Options.Add(new QuestionOption { OptionText = opt.Opt, IsCorrect = opt.Ok });
                }
                assessment.Questions.Add(aq);
            }
            db.Assessments.Add(assessment);
        }

        // Seed Courses for Data Analytics, AI/ML, Cloud/DevOps, Cybersecurity
        var extraCourses = new List<Course>
        {
            new()
            {
                SkillCategoryId = catData.Id,
                Title = "Data Analytics Mastery: SQL, Excel & Power BI",
                Slug = "data-analytics-mastery",
                Summary = "Clean messy datasets, build star schemas in Power BI, write analytical SQL, and present KPI dashboards.",
                Description = "Hands-on Data Analyst curriculum covering exploratory analysis, DAX measures, and executive reporting.",
                Difficulty = DifficultyLevel.Intermediate,
                EstimatedHours = 18,
                PassingScore = 70,
                IsPublished = true,
                Modules =
                {
                    new CourseModule
                    {
                        Title = "Data Cleaning & Analytical SQL",
                        OrderIndex = 1,
                        Lessons =
                        {
                            new Lesson { Title = "Exploratory Data Analysis & KPI Design", Content = "Learn how to frame business questions, clean missing values, and define actionable KPIs.", DurationMinutes = 25, OrderIndex = 1 },
                            new Lesson { Title = "Power BI Star Schema & DAX Measures", Content = "Model fact/dimension tables and write CALCULATE measures.", DurationMinutes = 30, OrderIndex = 2 }
                        }
                    }
                }
            },
            new()
            {
                SkillCategoryId = catAi.Id,
                Title = "Generative AI, RAG & Agentic Engineering",
                Slug = "generative-ai-rag-agents",
                Summary = "Build production AI apps with Gemini, embeddings, RAG pipelines, and structured tool calling.",
                Description = "End-to-end AI engineering course covering prompt design, vector search, evals, and autonomous agents.",
                Difficulty = DifficultyLevel.Intermediate,
                EstimatedHours = 20,
                PassingScore = 70,
                IsPublished = true,
                Modules =
                {
                    new CourseModule
                    {
                        Title = "LLMs, RAG & Tool Calling",
                        OrderIndex = 1,
                        Lessons =
                        {
                            new Lesson { Title = "Structured Prompting & JSON Schemas", Content = "Design reliable prompts with few-shot examples and schema validation.", DurationMinutes = 25, OrderIndex = 1 },
                            new Lesson { Title = "Building Grounded RAG Pipelines", Content = "Chunk documents, generate embeddings, and evaluate retrieval accuracy.", DurationMinutes = 35, OrderIndex = 2 }
                        }
                    }
                }
            },
            new()
            {
                SkillCategoryId = catCloud.Id,
                Title = "Cloud & DevOps: Docker, AWS & CI/CD",
                Slug = "cloud-devops-docker-aws",
                Summary = "Containerize full-stack apps with Docker, deploy on AWS/Azure, and automate CI/CD.",
                Description = "Practical cloud engineering course for shipping reliable, scalable services.",
                Difficulty = DifficultyLevel.Intermediate,
                EstimatedHours = 16,
                PassingScore = 70,
                IsPublished = true,
                Modules =
                {
                    new CourseModule
                    {
                        Title = "Containers & Pipelines",
                        OrderIndex = 1,
                        Lessons =
                        {
                            new Lesson { Title = "Multi-Stage Dockerfiles & Kubernetes Pods", Content = "Build slim container images and orchestrate deployments.", DurationMinutes = 30, OrderIndex = 1 }
                        }
                    }
                }
            },
            new()
            {
                SkillCategoryId = catSec.Id,
                Title = "Cybersecurity & OWASP API Defense",
                Slug = "cybersecurity-owasp-defense",
                Summary = "Secure web apps and APIs against OWASP Top 10 vulnerabilities, broken auth, and injection attacks.",
                Description = "Practical application security training for developers and security analysts.",
                Difficulty = DifficultyLevel.Intermediate,
                EstimatedHours = 12,
                PassingScore = 70,
                IsPublished = true,
                Modules =
                {
                    new CourseModule
                    {
                        Title = "AppSec & Threat Modeling",
                        OrderIndex = 1,
                        Lessons =
                        {
                            new Lesson { Title = "Preventing SQLi, XSS & Broken Access Control", Content = "Apply defense-in-depth across frontend and ASP.NET Core APIs.", DurationMinutes = 25, OrderIndex = 1 }
                        }
                    }
                }
            }
        };

        db.Courses.AddRange(extraCourses);
        await db.SaveChangesAsync();
    }

    private static async Task SeedUniversalCareersAsync(QyntraDbContext db)
    {
        var catHr = new SkillCategory { Name = "HR & Management", Slug = "hr-management", Description = "Talent acquisition, HR operations, project management, and leadership.", DisplayOrder = 11 };
        var catMkt = new SkillCategory { Name = "Digital Marketing & Sales", Slug = "digital-marketing", Description = "SEO, Google Ads, social media, performance marketing, and B2B sales.", DisplayOrder = 12 };
        var catFin = new SkillCategory { Name = "Finance & Accounting", Slug = "finance-accounting", Description = "Financial analysis, accounting principles, taxation, and banking.", DisplayOrder = 13 };
        var catOther = new SkillCategory { Name = "Other Professional Careers", Slug = "other-careers", Description = "Business analysis, operations, communication, and aptitude.", DisplayOrder = 14 };

        db.SkillCategories.AddRange(catHr, catMkt, catFin, catOther);
        await db.SaveChangesAsync();

        var skills = new List<Skill>
        {
            new() { SkillCategoryId = catHr.Id, Name = "HR & Talent Acquisition", Slug = "hr-talent", Description = "Sourcing, behavioral interviewing, onboarding, and retention.", IsPopular = true },
            new() { SkillCategoryId = catHr.Id, Name = "Project & Product Management", Slug = "project-management", Description = "Agile/Scrum, roadmapping, risk management, and stakeholder alignment.", IsPopular = true },
            new() { SkillCategoryId = catMkt.Id, Name = "Digital Marketing & SEO", Slug = "digital-marketing-seo", Description = "On-page/technical SEO, keyword strategy, and funnel conversion.", IsPopular = true },
            new() { SkillCategoryId = catMkt.Id, Name = "Performance Marketing & Sales", Slug = "performance-sales", Description = "ROAS, CAC, Google/Meta Ads, and consultative sales.", IsPopular = false },
            new() { SkillCategoryId = catFin.Id, Name = "Financial Analysis", Slug = "financial-analysis", Description = "P&L, balance sheet, cash flow, DCF, and ratio analysis.", IsPopular = true },
            new() { SkillCategoryId = catFin.Id, Name = "Accounting & Taxation", Slug = "accounting-tax", Description = "Double-entry bookkeeping, GST, auditing, and compliance.", IsPopular = false },
            new() { SkillCategoryId = catOther.Id, Name = "Business Analysis", Slug = "business-analysis", Description = "BRD/FRD, stakeholder interviews, process mapping, and UAT.", IsPopular = true },
            new() { SkillCategoryId = catOther.Id, Name = "Aptitude & Communication", Slug = "aptitude-communication", Description = "Logical reasoning, quantitative aptitude, and workplace communication.", IsPopular = false }
        };

        db.Skills.AddRange(skills);
        await db.SaveChangesAsync();

        var specs = new Dictionary<string, (string Title, string Desc, DifficultyLevel Diff, (string Q, QuestionType T, string Topic, string Exp, (string Opt, bool Ok)[] Opts, string? Short)[] Questions)>
        {
            ["hr-talent"] = ("HR Operations & Talent Acquisition", "Hiring pipelines, employee engagement, and labor compliance.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which interview method evaluates candidates using past real-world behavior?", QuestionType.MultipleChoice, "Interviewing", "STAR (Situation, Task, Action, Result) behavioral interviewing predicts future job performance.", new[] { ("Structured Behavioral (STAR)", true), ("Unstructured Small Talk", false), ("Guesswork", false), ("Astrology", false) }, null),
                ("Employee retention depends only on salary and never on career growth or culture.", QuestionType.TrueFalse, "Retention", "Growth opportunities, recognition, and manager support strongly drive retention.", new[] { ("True", false), ("False", true) }, null)
            }),
            ["project-management"] = ("Agile Project & Product Management", "Scrum ceremonies, prioritization, and delivery metrics.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which Agile artifact contains the prioritized list of all desired product features and fixes?", QuestionType.MultipleChoice, "Scrum", "The Product Backlog is the single prioritized source of work for the team.", new[] { ("Product Backlog", true), ("Burndown Chart", false), ("Retrospective Note", false), ("Gantt Archive", false) }, null),
                ("In Scrum, a Sprint Retrospective focuses on how the team can improve its process for the next sprint.", QuestionType.TrueFalse, "Scrum", "Retrospectives inspect team workflow and identify actionable improvements.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["digital-marketing-seo"] = ("Digital Marketing, SEO & Content Growth", "Search rankings, CTR, funnels, and analytics.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which tag tells search engines the preferred URL when duplicate or similar pages exist?", QuestionType.MultipleChoice, "Technical SEO", "The `rel='canonical'` link tag consolidates ranking signals to one URL.", new[] { ("Canonical Tag", true), ("Marquee Tag", false), ("Script Tag", false), ("Line Break Tag", false) }, null),
                ("Organic traffic comes from unpaid search engine results rather than paid ad clicks.", QuestionType.TrueFalse, "SEO", "Organic search traffic is earned via relevance and authority.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["performance-sales"] = ("Performance Marketing & B2B Sales", "CAC, LTV, ROAS, and conversion optimization.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("What does ROAS stand for in paid digital advertising?", QuestionType.MultipleChoice, "Ad Metrics", "Return On Ad Spend measures gross revenue generated per unit of ad spend.", new[] { ("Return On Ad Spend", true), ("Rate Of Active Sessions", false), ("Reach On All Sites", false), ("Revenue Over Annual Sales", false) }, null),
                ("A healthy SaaS or e-commerce business aims for Customer Lifetime Value (LTV) to exceed Customer Acquisition Cost (CAC).", QuestionType.TrueFalse, "Unit Economics", "LTV > CAC is fundamental for sustainable unit economics.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["financial-analysis"] = ("Financial Analysis & Modeling", "Three-statement modeling, ratios, and valuation.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which financial statement shows a company's assets, liabilities, and equity at a specific point in time?", QuestionType.MultipleChoice, "Financial Statements", "The Balance Sheet is a snapshot at a specific date.", new[] { ("Balance Sheet", true), ("Income Statement", false), ("Cash Flow Statement", false), ("Trial Memo", false) }, null),
                ("EBITDA stands for Earnings Before Interest, Taxes, Depreciation, and Amortization.", QuestionType.TrueFalse, "Metrics", "EBITDA measures core operating profitability.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["accounting-tax"] = ("Accounting Principles & Auditing", "Accrual accounting, ledgers, and compliance.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Under double-entry bookkeeping, every debit entry must have a corresponding credit entry of equal value.", QuestionType.TrueFalse, "Bookkeeping", "Debits always equal credits to keep the accounting equation balanced.", new[] { ("True", true), ("False", false) }, null)
            }),
            ["business-analysis"] = ("Business Analysis & Requirements Engineering", "BRD, user stories, gap analysis, and UAT.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("What does UAT stand for before a software release goes live?", QuestionType.MultipleChoice, "Delivery", "User Acceptance Testing validates that the system meets business requirements.", new[] { ("User Acceptance Testing", true), ("Universal API Token", false), ("Unified Array Table", false), ("User Auth Timeout", false) }, null)
            }),
            ["aptitude-communication"] = ("Quantitative Aptitude & Workplace Communication", "Problem solving, clarity, and professional etiquette.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("If a project takes 6 developers 10 days, how many days will 12 developers take at the same pace?", QuestionType.MultipleChoice, "Aptitude", "Doubling the workforce halves the time (6*10 / 12 = 5 days).", new[] { ("5 days", true), ("10 days", false), ("20 days", false), ("12 days", false) }, null)
            })
        };

        foreach (var skill in skills)
        {
            if (!specs.TryGetValue(skill.Slug, out var spec)) continue;
            var assessment = new Assessment
            {
                SkillId = skill.Id,
                Title = spec.Title,
                Description = spec.Desc,
                Difficulty = spec.Diff,
                DurationMinutes = 15,
                PassingPercentage = 60,
                IsAIGenerated = false,
                IsPublished = true
            };
            int order = 1;
            foreach (var q in spec.Questions)
            {
                var aq = new AssessmentQuestion
                {
                    QuestionText = q.Q,
                    QuestionType = q.T,
                    Topic = q.Topic,
                    Explanation = q.Exp,
                    CorrectShortAnswer = q.Short,
                    OrderIndex = order++
                };
                foreach (var opt in q.Opts)
                {
                    aq.Options.Add(new QuestionOption { OptionText = opt.Opt, IsCorrect = opt.Ok });
                }
                assessment.Questions.Add(aq);
            }
            db.Assessments.Add(assessment);
        }

        await db.SaveChangesAsync();
    }
}
