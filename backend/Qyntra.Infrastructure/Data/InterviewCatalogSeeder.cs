using Microsoft.EntityFrameworkCore;
using Qyntra.Domain.Entities;

namespace Qyntra.Infrastructure.Data;

public static class InterviewCatalogSeeder
{
    public static async Task SeedAsync(QyntraDbContext db)
    {
        if (await db.InterviewCategories.AnyAsync()) return;

        var catalog = new (string Name, string Desc, (string Role, string Skills, bool Popular)[] Roles)[]
        {
            ("Software Development & Programming", "Core programming languages and general software engineering roles.", new[]
            {
                ("Software Engineer", "DSA, System Design, OOP, Git, Problem Solving", true),
                ("Software Developer", "Clean Code, OOP, Testing, Debugging, APIs", false),
                ("Full Stack Developer", "Frontend, Backend, Databases, REST APIs, Auth", true),
                ("Backend Developer", "APIs, Databases, Caching, Security, Scalability", true),
                ("Frontend Developer", "HTML, CSS, JavaScript, React, Performance", true),
                ("C# Developer", "C#, .NET, LINQ, Async/Await, OOP", false),
                ("C Developer", "Pointers, Memory Management, Structs, Bitwise", false),
                ("C++ Developer", "STL, RAII, Smart Pointers, Concurrency", false),
                ("Java Developer", "Core Java, JVM, Spring Boot, Concurrency", true),
                ("Python Developer", "Python, FastAPI/Django, OOP, Async, Testing", true),
                ("JavaScript Developer", "ES2024+, Event Loop, Closures, Async", false),
                ("TypeScript Developer", "Type Systems, Generics, Narrowing, Utility Types", false),
                ("PHP Developer", "PHP 8, Laravel, Composer, MySQL, Security", false),
                ("Ruby Developer", "Ruby on Rails, ActiveRecord, RSpec, MVC", false),
                ("Go Developer", "Goroutines, Channels, Concurrency, gRPC", false),
                ("Rust Developer", "Ownership, Borrowing, Lifetimes, Cargo", false),
                ("Kotlin Developer", "Coroutines, Null Safety, JVM/Android", false),
                ("Swift Developer", "ARC, Protocols, SwiftUI, Concurrency", false)
            }),
            (".NET & Microsoft Technologies", "Enterprise .NET, ASP.NET Core, Azure, and SQL Server ecosystem.", new[]
            {
                ("ASP.NET Core Developer", "ASP.NET Core, Middleware, DI, EF Core, JWT", true),
                ("ASP.NET MVC Developer", "Controllers, Razor Views, Model Binding, Filters", false),
                ("ASP.NET Web API Developer", "REST APIs, OpenAPI, Versioning, Rate Limiting", false),
                (".NET Developer", ".NET 10, C#, LINQ, Dependency Injection", false),
                ("C# Advanced Engineer", "Memory/Span<T>, Channels, Reflection, Roslyn", false),
                ("Entity Framework Core Specialist", "Migrations, Change Tracking, AsNoTracking, LINQ", false),
                ("LINQ Specialist", "Deferred Execution, IQueryable, Expression Trees", false),
                ("SQL Server Developer", "T-SQL, Indexing, Execution Plans, Stored Procs", true),
                ("Azure Developer", "Azure Functions, App Service, Service Bus, Key Vault", false),
                ("Blazor Developer", "Blazor Server/WASM, SignalR, Razor Components", false),
                ("Microservices with .NET", "gRPC, RabbitMQ, Saga Pattern, Docker, HealthChecks", false)
            }),
            ("Frontend Development", "Modern web UI frameworks, styling, and browser architecture.", new[]
            {
                ("React.js Developer", "Hooks, State Management, RSC, Reconciliation", true),
                ("Next.js Developer", "App Router, SSR/SSG, Server Actions, Caching", true),
                ("Angular Developer", "Signals, RxJS, Dependency Injection, TypeScript", false),
                ("Vue.js Developer", "Composition API, Pinia, Vue Router, Reactivity", false),
                ("HTML & CSS Specialist", "Semantic HTML5, Flexbox, Grid, Accessibility", false),
                ("Tailwind CSS Developer", "Utility Design Systems, Responsive Tokens, Dark Mode", false),
                ("Bootstrap Developer", "12-Column Grid, Components, Utilities", false),
                ("UI Developer", "Responsive UI, Cross-Browser, Accessibility, CSS", false),
                ("Frontend Architect", "Microfrontends, Core Web Vitals, Bundle Optimization", false)
            }),
            ("Data Analytics & Business Intelligence", "SQL, Excel, Power BI, Tableau, and business decision analytics.", new[]
            {
                ("Data Analyst", "SQL, Excel, Power BI, Python, Data Cleaning, KPIs", true),
                ("Business Analyst", "Requirements, SQL, Stakeholder Comms, Dashboards", true),
                ("Data Scientist", "Statistics, Python, ML Modeling, Feature Engineering", true),
                ("Data Engineer", "ETL/ELT, Spark, Airflow, Data Warehousing, SQL", false),
                ("Power BI Developer", "DAX, Power Query, Star Schema, RLS, Dashboards", true),
                ("Tableau Developer", "LOD Expressions, Calculated Fields, Dashboards", false),
                ("Excel Expert", "Pivot Tables, XLOOKUP, Power Query, Macros/VBA", false),
                ("SQL Analyst", "CTEs, Window Functions, Aggregations, Joins", false),
                ("Business Intelligence Developer", "Data Modeling, ETL, SSRS/Power BI, KPIs", false),
                ("MIS Executive", "Excel Reporting, Automation, Data Accuracy, Dashboards", false),
                ("Reporting Analyst", "KPI Tracking, Automated Reports, SQL, Visualization", false),
                ("Data Visualization Specialist", "Storytelling, Chart Selection, Accessibility, BI", false),
                ("Analytics Engineer", "dbt, SQL Modeling, Testing, Data Quality", false)
            }),
            ("Artificial Intelligence & Machine Learning", "ML, Deep Learning, Generative AI, LLMs, and Agentic systems.", new[]
            {
                ("Artificial Intelligence Engineer", "Python, ML, LLMs, RAG, Vector DBs, Evaluation", true),
                ("AI Developer", "Gemini/OpenAI APIs, Function Calling, Prompting", false),
                ("Machine Learning Engineer", "Scikit-learn, Feature Pipelines, MLOps, Evaluation", true),
                ("Deep Learning Engineer", "PyTorch, Transformers, Backprop, CNNs/RNNs", false),
                ("Generative AI Engineer", "LLMs, RAG, Embeddings, Fine-Tuning, Guardrails", true),
                ("Prompt Engineer", "Structured Outputs, Few-Shot, Chain-of-Thought, Evals", false),
                ("NLP Engineer", "Tokenization, Transformers, NER, Semantic Search", false),
                ("Computer Vision Engineer", "OpenCV, YOLO, ViT, Image Segmentation", false),
                ("LLM Engineer", "Context Windows, Quantization, vLLM, Inference", false),
                ("AI Researcher", "Papers, Model Architecture, Ablations, Benchmarks", false),
                ("Data Science with AI", "EDA, Predictive Modeling, GenAI Copilots", false),
                ("AI Automation Developer", "Workflows, APIs, Webhooks, Document Extraction", false),
                ("Agentic AI Developer", "Tool Calling, Memory, Multi-Agent Orchestration, Evals", true)
            }),
            ("Cloud Computing & DevOps", "AWS, Azure, GCP, containers, Kubernetes, and CI/CD.", new[]
            {
                ("Cloud Engineer", "IAM, VPC, Compute, Storage, Cost Optimization", true),
                ("DevOps Engineer", "CI/CD, Docker, Kubernetes, Terraform, Monitoring", true),
                ("AWS Developer", "Lambda, S3, DynamoDB, API Gateway, IAM", false),
                ("AWS Solutions Architect", "High Availability, Multi-AZ, VPC, Well-Architected", false),
                ("Microsoft Azure Engineer", "AKS, App Service, Entra ID, Azure DevOps", false),
                ("Google Cloud Platform Engineer", "GKE, Cloud Run, BigQuery, IAM, Pub/Sub", false),
                ("Docker Specialist", "Multi-stage Builds, Networking, Volumes, Security", false),
                ("Kubernetes Engineer", "Pods, Deployments, Ingress, Helm, Autoscaling", false),
                ("CI/CD Engineer", "GitHub Actions, Pipelines, Artifacts, Rollbacks", false),
                ("Linux Administrator", "Shell, systemd, Permissions, Networking, Logs", false),
                ("Site Reliability Engineer", "SLOs/SLIs, Incident Response, Observability", false),
                ("Infrastructure Engineer", "Terraform, IaC, Load Balancing, DNS", false)
            }),
            ("Cybersecurity & Networking", "Security operations, ethical hacking, network defense, and protocols.", new[]
            {
                ("Cybersecurity Analyst", "SIEM, Threat Detection, OWASP Top 10, Incident Response", true),
                ("Ethical Hacker", "Reconnaissance, Vulnerability Scanning, Exploitation", false),
                ("Penetration Tester", "Web App Pentesting, Burp Suite, Privilege Escalation", false),
                ("Security Engineer", "AppSec, Zero Trust, Cryptography, Cloud Security", false),
                ("SOC Analyst", "Log Analysis, Triage, MITRE ATT&CK, Playbooks", false),
                ("Network Engineer", "TCP/IP, Routing, Switching, VLANs, Firewalls", false),
                ("Network Administrator", "DNS, DHCP, VPNs, Troubleshooting, Monitoring", false),
                ("Information Security Analyst", "ISO 27001, Risk Assessment, Access Control", false),
                ("Security Operations Engineer", "SOAR, Threat Hunting, Endpoint Security", false)
            }),
            ("Database & System Design", "Relational/NoSQL databases, distributed systems, and DSA.", new[]
            {
                ("System Design Interview", "Load Balancing, Caching, Sharding, Queues, CAP", true),
                ("Data Structures & Algorithms", "Arrays, Trees, Graphs, DP, Time/Space Complexity", true),
                ("SQL Developer", "Joins, CTEs, Window Functions, Query Optimization", false),
                ("Database Administrator (DBA)", "Backups, Replication, Locking, Performance Tuning", false),
                ("MySQL Developer", "InnoDB, Indexing, EXPLAIN, Partitioning", false),
                ("PostgreSQL Developer", "JSONB, GIN Indexes, MVCC, CTEs", false),
                ("MongoDB Developer", "Document Modeling, Aggregation Pipelines, Sharding", false),
                ("Oracle Database Developer", "PL/SQL, Partitioning, Tablespaces, Tuning", false),
                ("Database Architect", "Normalization, Star Schema, High Availability", false)
            }),
            ("Testing & Quality Assurance", "Manual testing, test automation, API testing, and performance.", new[]
            {
                ("QA Engineer", "Test Plans, Bug Lifecycle, Regression, Automation", true),
                ("Manual Tester", "Test Cases, Boundary Analysis, Exploratory Testing", false),
                ("Automation Tester", "POM, CI Integration, Assertions, Flake Handling", false),
                ("Selenium Tester", "WebDriver, Locators, Waits, Grid", false),
                ("Playwright Tester", "Auto-wait, Tracing, Network Mocking, E2E", false),
                ("Cypress Tester", "E2E Testing, Intercepts, Custom Commands", false),
                ("API Tester", "Postman, REST Contracts, Auth, Status Codes", false),
                ("Software Test Engineer", "Unit, Integration, E2E Strategy, Coverage", false),
                ("Performance Tester", "JMeter/k6, Load vs Stress Testing, Bottlenecks", false)
            }),
            ("Mobile App Development", "Native Android/iOS and cross-platform mobile engineering.", new[]
            {
                ("Mobile App Developer", "Lifecycle, Offline Storage, Push Notifications, UI", false),
                ("Android Developer", "Kotlin, Jetpack Compose, Coroutines, Room", false),
                ("iOS Developer", "Swift, SwiftUI, Combine, CoreData", false),
                ("Flutter Developer", "Dart, Widgets, State Management, Platform Channels", true),
                ("React Native Developer", "Metro, Native Modules, Navigation, Performance", false)
            }),
            ("HR & Management", "Human resources, recruitment, project/product leadership.", new[]
            {
                ("HR Interview", "Strengths, Teamwork, Conflict Resolution, Culture Fit", true),
                ("HR Executive", "Onboarding, Payroll Basics, Employee Relations, Policies", false),
                ("HR Recruiter", "Sourcing, Screening, ATS, Candidate Experience", false),
                ("Talent Acquisition Specialist", "Hiring Pipelines, Employer Branding, Offers", false),
                ("HR Manager", "Performance Appraisals, Retention, Compliance", false),
                ("Project Manager", "Agile/Scrum, Risk Management, Timelines, Stakeholders", true),
                ("Product Manager", "Roadmaps, PRDs, Metrics, Prioritization, User Discovery", true),
                ("Business Development Executive", "Lead Gen, Pitching, CRM, Negotiation", false),
                ("Operations Manager", "Process Optimization, SLAs, Resource Planning", false),
                ("Team Leader", "Delegation, Mentoring, Sprint Delivery, Conflict Resolution", false)
            }),
            ("Digital Marketing & Sales", "SEO, paid acquisition, content strategy, and B2B/B2C sales.", new[]
            {
                ("Digital Marketing Executive", "SEO, SEM, Analytics, Funnels, Campaigns", true),
                ("SEO Specialist", "Technical SEO, Keyword Research, Backlinks, Core Vitals", false),
                ("Social Media Manager", "Content Calendars, Engagement, Brand Voice, Reels", false),
                ("Content Writer", "Copywriting, Storytelling, SEO Writing, Editing", false),
                ("Google Ads Specialist", "PPC, Bidding, Quality Score, Conversion Tracking", false),
                ("Performance Marketing Manager", "ROAS, CAC, LTV, A/B Testing, Attribution", false),
                ("Sales Executive", "Discovery Calls, Objection Handling, Closing, Pipeline", false),
                ("Marketing Manager", "Go-to-Market, Positioning, Budget, Omnichannel", false),
                ("Email Marketing Specialist", "Segmentation, Deliverability, Drip Campaigns, CTR", false)
            }),
            ("UI/UX & Creative Design", "User research, wireframing, Figma design systems, and visual craft.", new[]
            {
                ("UI/UX Designer", "User Flows, Wireframes, Figma, Usability Testing", true),
                ("UI Designer", "Typography, Color Systems, Spacing, Design Tokens", false),
                ("UX Designer", "User Research, Personas, Information Architecture", false),
                ("Product Designer", "End-to-End Design, Prototyping, Metrics, Handoff", false),
                ("Graphic Designer", "Visual Hierarchy, Branding, Print & Digital Assets", false),
                ("Web Designer", "Responsive Layouts, Landing Pages, Accessibility", false),
                ("Figma Designer", "Auto Layout, Variants, Components, Prototyping", false),
                ("Motion Graphics Designer", "Keyframes, Easing, Micro-interactions, Video", false)
            }),
            ("Finance & Accounting", "Accounting, financial modeling, banking, audit, and taxation.", new[]
            {
                ("Accountant", "Journal Entries, Balance Sheet, P&L, Reconciliation", true),
                ("Financial Analyst", "Financial Modeling, DCF, Variance Analysis, Excel", true),
                ("Financial Advisor", "Portfolio Allocation, Risk Profiling, Wealth Planning", false),
                ("Banking Interview", "KYC, Credit Risk, Monetary Policy, Retail Banking", false),
                ("Investment Analyst", "Valuation, Equity Research, Ratios, Market Trends", false),
                ("Tax Consultant", "Direct/Indirect Tax, GST, Compliance, Filing", false),
                ("Audit Executive", "Internal Controls, Sampling, Risk Audit, Reporting", false),
                ("Accounts Executive", "AP/AR, Tally/ERP, Invoicing, Ledger Management", false)
            }),
            ("Other Professional Careers", "Core engineering, teaching, support, government, and fresher interviews.", new[]
            {
                ("Fresh Graduate Interview", "Fundamentals, Projects, Teamwork, Learning Mindset", true),
                ("Civil Engineer", "Structural Analysis, Concrete Mix, AutoCAD, Site Safety", false),
                ("Mechanical Engineer", "Thermodynamics, CAD, Manufacturing, Materials", false),
                ("Electrical Engineer", "Circuits, Power Systems, Transformers, Control", false),
                ("Electronics Engineer", "Embedded Systems, Microcontrollers, PCB, Signals", false),
                ("Teacher / Educator", "Pedagogy, Lesson Planning, Student Engagement", false),
                ("Customer Support Executive", "Empathy, Ticket Resolution, SLAs, De-escalation", false),
                ("Operations Executive", "Logistics, Vendor Coordination, Process Compliance", false),
                ("Government Job Interview", "Current Affairs, Ethics, Administration, Aptitude", false)
            })
        };

        int order = 1;
        var seenSlugs = new HashSet<string>();
        foreach (var (catName, catDesc, roles) in catalog)
        {
            var catSlug = ToSlug(catName);
            var category = new InterviewCategory
            {
                Name = catName,
                Slug = catSlug,
                Description = catDesc,
                DisplayOrder = order++
            };

            foreach (var (roleName, skills, popular) in roles)
            {
                var baseSlug = ToSlug(roleName);
                var roleSlug = seenSlugs.Add(baseSlug) ? baseSlug : $"{baseSlug}-{order}";
                category.Roles.Add(new InterviewRole
                {
                    Name = roleName,
                    Slug = roleSlug,
                    DefaultSkillsCsv = skills,
                    IsPopular = popular
                });
            }

            db.InterviewCategories.Add(category);
        }

        await db.SaveChangesAsync();
    }

    private static string ToSlug(string text) =>
        new string(text.ToLowerInvariant()
            .Replace("&", "and")
            .Replace("+", "plus")
            .Replace("#", "sharp")
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray())
        .Trim('-');
}
