using Qyntra.Domain.Entities;
using Qyntra.Domain.Enums;

namespace Qyntra.Infrastructure.Data;

public static class SkillAssessmentSeedData
{
    public static List<Assessment> BuildAllSkillAssessments(List<Skill> skills)
    {
        var specs = new Dictionary<string, (string Title, string Desc, DifficultyLevel Diff, (string Q, QuestionType T, string Topic, string Exp, (string Opt, bool Ok)[] Opts, string? Short)[] Questions)>
        {
            ["csharp"] = ("C# & .NET Core Foundations", "C# syntax, LINQ, async/await, and memory management.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which keyword enables asynchronous method execution without blocking the calling thread in C#?", QuestionType.MultipleChoice, "Async/Await", "The `await` operator yields control back to the caller until the awaited Task completes.", new[] { ("await", true), ("yield", false), ("lock", false), ("volatile", false) }, null),
                ("In C#, `IEnumerable<T>` executes LINQ queries immediately upon definition.", QuestionType.TrueFalse, "LINQ", "`IEnumerable<T>` uses deferred execution; queries execute when enumerated.", new[] { ("True", false), ("False", true) }, null),
                ("Which C# type is a value type allocated on the stack (when not boxed)?", QuestionType.MultipleChoice, "Memory & Types", "`struct` is a value type in C#, whereas `class`, `delegate`, and `string` are reference types.", new[] { ("struct", true), ("class", false), ("interface", false), ("string", false) }, null),
                ("What does the `using` statement guarantee when working with `IDisposable` objects?", QuestionType.ShortAnswer, "Resource Management", "It guarantees Dispose() is called automatically when leaving scope.", Array.Empty<(string, bool)>(), "Calls Dispose automatically")
            }),
            ["java"] = ("Core Java & JVM Internals", "OOP, collections, streams, and JVM memory.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which Java collection guarantees unique elements and O(1) average lookup?", QuestionType.MultipleChoice, "Collections", "`HashSet` stores unique elements backed by a hash table.", new[] { ("HashSet", true), ("ArrayList", false), ("LinkedList", false), ("Vector", false) }, null),
                ("In Java, `String` objects are mutable by default.", QuestionType.TrueFalse, "Strings", "`String` is immutable in Java; `StringBuilder` is used for mutable strings.", new[] { ("True", false), ("False", true) }, null),
                ("Which keyword prevents a method from being overridden in a subclass?", QuestionType.MultipleChoice, "OOP", "The `final` keyword prevents method overriding and class inheritance.", new[] { ("final", true), ("static", false), ("abstract", false), ("transient", false) }, null)
            }),
            ["python"] = ("Pythonic Engineering & Data", "Comprehensions, decorators, typing, and generators.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("What is the main advantage of a Python generator (`yield`) over returning a list?", QuestionType.MultipleChoice, "Generators", "Generators produce items lazily on demand, saving memory on large sequences.", new[] { ("Lazy evaluation with constant memory", true), ("Faster disk writes", false), ("Automatic multithreading", false), ("Static compilation", false) }, null),
                ("In Python, tuples are immutable once created.", QuestionType.TrueFalse, "Data Types", "Tuples cannot be modified after creation, unlike lists.", new[] { ("True", true), ("False", false) }, null),
                ("What built-in keyword is used to handle exceptions in Python?", QuestionType.ShortAnswer, "Error Handling", "`try` and `except` blocks handle runtime exceptions.", Array.Empty<(string, bool)>(), "try except")
            }),
            ["javascript"] = ("Modern JavaScript (ES2024+)", "Closures, event loop, promises, and scope.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which queue has higher priority in the JavaScript event loop: Microtasks or Macrotasks?", QuestionType.MultipleChoice, "Event Loop", "Microtasks (e.g., Promise `.then`) drain completely before the next macrotask (`setTimeout`).", new[] { ("Microtask queue", true), ("Macrotask queue", false), ("Both run in random order", false), ("Neither", false) }, null),
                ("`===` checks both value and type without implicit coercion.", QuestionType.TrueFalse, "Operators", "Strict equality (`===`) does not perform type coercion.", new[] { ("True", true), ("False", false) }, null),
                ("What is a closure in JavaScript?", QuestionType.ShortAnswer, "Closures", "A function bundled together with references to its surrounding lexical environment.", Array.Empty<(string, bool)>(), "Function remembering its lexical scope")
            }),
            ["typescript"] = ("TypeScript Type Systems", "Generics, union types, narrowing, and utility types.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which TypeScript utility type makes all properties of `T` optional?", QuestionType.MultipleChoice, "Utility Types", "`Partial<T>` constructs a type with all properties of `T` set to optional.", new[] { ("Partial<T>", true), ("Required<T>", false), ("Readonly<T>", false), ("Pick<T, K>", false) }, null),
                ("The `unknown` type is safer than `any` because you must narrow it before using it.", QuestionType.TrueFalse, "Type Safety", "`unknown` forces type checking or narrowing before accessing properties.", new[] { ("True", true), ("False", false) }, null),
                ("Which keyword defines a reusable type alias or union?", QuestionType.ShortAnswer, "Syntax", "The `type` keyword defines type aliases and unions.", Array.Empty<(string, bool)>(), "type")
            }),
            ["cpp"] = ("Modern C++ & STL", "Pointers, RAII, smart pointers, and STL containers.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which smart pointer enforces exclusive ownership of a dynamically allocated object?", QuestionType.MultipleChoice, "Memory Management", "`std::unique_ptr` enforces single, exclusive ownership with zero overhead.", new[] { ("std::unique_ptr", true), ("std::shared_ptr", false), ("std::weak_ptr", false), ("raw pointer", false) }, null),
                ("In C++, `std::vector` stores elements in contiguous memory.", QuestionType.TrueFalse, "STL", "`std::vector` guarantees contiguous storage, enabling O(1) random access.", new[] { ("True", true), ("False", false) }, null),
                ("What does RAII stand for in C++?", QuestionType.ShortAnswer, "RAII", "Resource Acquisition Is Initialization ties resource lifetime to object scope.", Array.Empty<(string, bool)>(), "Resource Acquisition Is Initialization")
            }),
            ["html"] = ("Semantic HTML5 & Accessibility", "Semantic tags, ARIA, forms, and SEO.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which HTML5 element represents self-contained content such as a blog post or news card?", QuestionType.MultipleChoice, "Semantics", "`<article>` represents independent, self-contained content.", new[] { ("<article>", true), ("<div>", false), ("<span>", false), ("<br>", false) }, null),
                ("Every `<img>` element should include an `alt` attribute for accessibility.", QuestionType.TrueFalse, "Accessibility", "`alt` text enables screen readers to describe images.", new[] { ("True", true), ("False", false) }, null),
                ("Which attribute links a `<label>` to an `<input>` by its ID?", QuestionType.ShortAnswer, "Forms", "The `for` attribute on `<label>` binds it to the input's `id`.", Array.Empty<(string, bool)>(), "for")
            }),
            ["css"] = ("Modern CSS, Flexbox & Grid", "Layout systems, specificity, and responsive design.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which CSS layout module is designed for 2-dimensional (rows AND columns) layouts?", QuestionType.MultipleChoice, "Layout", "CSS Grid handles both rows and columns simultaneously.", new[] { ("CSS Grid", true), ("Flexbox", false), ("Float", false), ("Inline-block", false) }, null),
                ("An ID selector (`#header`) has higher specificity than a class selector (`.header`).", QuestionType.TrueFalse, "Specificity", "ID selectors have higher specificity weight (100) than class selectors (10).", new[] { ("True", true), ("False", false) }, null),
                ("Which CSS property controls the space inside an element's border?", QuestionType.ShortAnswer, "Box Model", "`padding` creates space between content and border.", Array.Empty<(string, bool)>(), "padding")
            }),
            ["react"] = ("React.js & Hooks Architecture", "Hooks, rendering lifecycle, memoization, and state.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which hook persists a mutable value across renders without triggering a re-render?", QuestionType.MultipleChoice, "Hooks", "`useRef` holds a mutable `.current` value without causing re-renders.", new[] { ("useRef", true), ("useState", false), ("useEffect", false), ("useMemo", false) }, null),
                ("Calling `setState` in React 19 inside event handlers automatically batches updates.", QuestionType.TrueFalse, "Rendering", "React 18+ and 19 batch state updates automatically.", new[] { ("True", true), ("False", false) }, null),
                ("Why should array indices generally NOT be used as `key` props in dynamic lists?", QuestionType.MultipleChoice, "Reconciliation", "Array indices break component state and reconciliation when items reorder.", new[] { ("It breaks component state when items reorder", true), ("It throws a syntax error", false), ("It disables CSS", false), ("It blocks useEffect", false) }, null)
            }),
            ["nextjs"] = ("Next.js App Router & RSC", "Server/Client components, routing, and caching.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which directive marks a component as a Client Component in Next.js App Router?", QuestionType.MultipleChoice, "App Router", "`\"use client\"` at the top of a file opts into client-side rendering and hooks.", new[] { ("\"use client\"", true), ("\"use server\"", false), ("\"client only\"", false), ("\"use browser\"", false) }, null),
                ("By default, components inside the Next.js `app/` directory are Server Components.", QuestionType.TrueFalse, "Server Components", "App Router components are Server Components by default.", new[] { ("True", true), ("False", false) }, null),
                ("Which file name defines the UI for a route segment in Next.js App Router?", QuestionType.ShortAnswer, "Routing", "`page.tsx` (or `page.js`) makes a route segment publicly accessible.", Array.Empty<(string, bool)>(), "page.tsx")
            }),
            ["angular"] = ("Angular Signals, RxJS & DI", "Components, services, RxJS observables, and DI.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which RxJS operator cancels the previous inner observable when a new value arrives?", QuestionType.MultipleChoice, "RxJS", "`switchMap` unsubscribes from previous inner observables on new emissions.", new[] { ("switchMap", true), ("mergeMap", false), ("concatMap", false), ("tap", false) }, null),
                ("Angular uses hierarchical dependency injection.", QuestionType.TrueFalse, "Dependency Injection", "Angular resolves providers up the injector tree.", new[] { ("True", true), ("False", false) }, null),
                ("Which decorator marks a TypeScript class as an Angular injectable service?", QuestionType.ShortAnswer, "Services", "`@Injectable()` registers metadata for Angular DI.", Array.Empty<(string, bool)>(), "@Injectable")
            }),
            ["bootstrap"] = ("Bootstrap Grid & Components", "12-column grid, breakpoints, and utility classes.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("How many columns does the standard Bootstrap grid system use?", QuestionType.MultipleChoice, "Grid System", "Bootstrap uses a responsive 12-column flexbox grid.", new[] { ("12", true), ("8", false), ("10", false), ("16", false) }, null),
                ("In Bootstrap 5, jQuery is required for all JavaScript components.", QuestionType.TrueFalse, "Dependencies", "Bootstrap 5 removed jQuery in favor of vanilla JavaScript.", new[] { ("True", false), ("False", true) }, null),
                ("Which class creates a responsive fixed-width container in Bootstrap?", QuestionType.ShortAnswer, "Containers", "`.container` provides a responsive fixed-width wrapper.", Array.Empty<(string, bool)>(), "container")
            }),
            ["tailwind-css"] = ("Tailwind CSS Design Systems", "Utility-first styling, responsive prefixes, and dark mode.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which responsive prefix in Tailwind applies styles at `min-width: 768px` and above?", QuestionType.MultipleChoice, "Responsive Design", "`md:` targets screens `>= 768px` in Tailwind's mobile-first system.", new[] { ("md:", true), ("sm:", false), ("lg:", false), ("xl:", false) }, null),
                ("Tailwind CSS uses a mobile-first breakpoint system.", QuestionType.TrueFalse, "Breakpoints", "Unprefixed utilities apply to all sizes; prefixes target `min-width` and up.", new[] { ("True", true), ("False", false) }, null),
                ("Which utility class sets `display: flex` in Tailwind CSS?", QuestionType.ShortAnswer, "Flexbox", "The `flex` class applies `display: flex`.", Array.Empty<(string, bool)>(), "flex")
            }),
            ["aspnet-core"] = ("ASP.NET Core Web API & Security", "Middleware, DI lifetimes, EF Core, and JWT.", DifficultyLevel.Advanced, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which DI service lifetime creates a single instance per HTTP request in ASP.NET Core?", QuestionType.MultipleChoice, "Dependency Injection", "`Scoped` services are created once per client request.", new[] { ("Scoped", true), ("Transient", false), ("Singleton", false), ("Static", false) }, null),
                ("`app.UseAuthorization()` must be registered before `app.UseAuthentication()`.", QuestionType.TrueFalse, "Middleware Pipeline", "Authentication must run before Authorization.", new[] { ("True", false), ("False", true) }, null),
                ("What EF Core method disables change tracking for read-only queries?", QuestionType.ShortAnswer, "Entity Framework Core", "`.AsNoTracking()` skips change tracker overhead.", Array.Empty<(string, bool)>(), "AsNoTracking")
            }),
            ["aspnet-mvc"] = ("ASP.NET MVC Patterns", "Controllers, Razor views, model binding, and filters.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which attribute prevents Cross-Site Request Forgery (CSRF) on POST actions?", QuestionType.MultipleChoice, "Security", "`[ValidateAntiForgeryToken]` validates the anti-forgery token submitted with forms.", new[] { ("[ValidateAntiForgeryToken]", true), ("[AllowAnonymous]", false), ("[HttpGet]", false), ("[NonAction]", false) }, null),
                ("`TempData` persists data across a single HTTP redirect.", QuestionType.TrueFalse, "State Management", "`TempData` is designed to survive a redirect and is cleared after being read.", new[] { ("True", true), ("False", false) }, null),
                ("What property checks whether incoming model validation succeeded in a controller?", QuestionType.ShortAnswer, "Model Validation", "`ModelState.IsValid` checks all validation attributes.", Array.Empty<(string, bool)>(), "ModelState.IsValid")
            }),
            ["web-api"] = ("Web API Design & OpenAPI", "HTTP verbs, status codes, versioning, and Swagger.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which HTTP status code indicates a resource was successfully created?", QuestionType.MultipleChoice, "HTTP Status Codes", "`201 Created` indicates successful creation of a new resource.", new[] { ("201 Created", true), ("200 OK", false), ("204 No Content", false), ("400 Bad Request", false) }, null),
                ("An idempotent HTTP method produces the same server state even if called multiple times.", QuestionType.TrueFalse, "HTTP Semantics", "GET, PUT, and DELETE are idempotent; POST is not.", new[] { ("True", true), ("False", false) }, null),
                ("Which HTTP status code should be returned when JWT authentication fails?", QuestionType.ShortAnswer, "Authentication", "`401 Unauthorized` indicates missing or invalid credentials.", Array.Empty<(string, bool)>(), "401")
            }),
            ["nodejs"] = ("Node.js Runtime & Streams", "Non-blocking I/O, streams, buffers, and Express.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Why are Node.js Streams preferred when reading multi-gigabyte files?", QuestionType.MultipleChoice, "Streams", "Streams process chunks incrementally instead of buffering the entire file in RAM.", new[] { ("Low constant memory usage via chunked processing", true), ("They bypass the OS kernel", false), ("They convert JSON to XML", false), ("They run in the browser", false) }, null),
                ("Node.js executes JavaScript on a single main event loop thread.", QuestionType.TrueFalse, "Architecture", "JS runs on a single event loop thread while libuv handles async I/O.", new[] { ("True", true), ("False", false) }, null),
                ("Which global object provides access to environment variables in Node.js?", QuestionType.ShortAnswer, "Environment", "`process.env` exposes environment variables.", Array.Empty<(string, bool)>(), "process.env")
            }),
            ["rest-api"] = ("RESTful API Architecture", "Statelessness, pagination, caching, and resource URIs.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which REST constraint states that the server stores no client session context between requests?", QuestionType.MultipleChoice, "REST Principles", "Statelessness requires each request to contain all context needed to process it.", new[] { ("Statelessness", true), ("Layered System", false), ("Code on Demand", false), ("Uniform Interface", false) }, null),
                ("PUT is typically used for full resource replacement while PATCH is used for partial updates.", QuestionType.TrueFalse, "HTTP Methods", "PATCH applies partial modifications; PUT replaces the target resource.", new[] { ("True", true), ("False", false) }, null),
                ("Which HTTP header is commonly used for conditional caching / optimistic concurrency?", QuestionType.ShortAnswer, "Caching", "`ETag` (and `If-None-Match` / `If-Match`) handles validation caching.", Array.Empty<(string, bool)>(), "ETag")
            }),
            ["sql-server"] = ("SQL Server & Query Optimization", "T-SQL, indexing strategies, and transactions.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("How many clustered indexes can a single SQL Server table have?", QuestionType.MultipleChoice, "Indexing", "A table can have only one clustered index because it defines physical row order.", new[] { ("1", true), ("2", false), ("16", false), ("Unlimited", false) }, null),
                ("A `LEFT JOIN` returns all rows from the right table even without matches.", QuestionType.TrueFalse, "Joins", "`LEFT JOIN` preserves all rows from the left table.", new[] { ("True", false), ("False", true) }, null),
                ("Which T-SQL command rolls back an uncommitted transaction?", QuestionType.ShortAnswer, "Transactions", "`ROLLBACK TRANSACTION` reverts changes in the current transaction.", Array.Empty<(string, bool)>(), "ROLLBACK")
            }),
            ["mysql"] = ("MySQL & InnoDB Internals", "Joins, InnoDB locking, and query tuning.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which MySQL storage engine supports ACID transactions and foreign keys by default?", QuestionType.MultipleChoice, "Storage Engines", "InnoDB is MySQL's default transactional ACID-compliant storage engine.", new[] { ("InnoDB", true), ("MyISAM", false), ("MEMORY", false), ("CSV", false) }, null),
                ("`EXPLAIN` in MySQL helps inspect how the optimizer executes a SELECT query.", QuestionType.TrueFalse, "Query Tuning", "`EXPLAIN` displays index usage, join types, and estimated rows.", new[] { ("True", true), ("False", false) }, null),
                ("Which clause filters grouped aggregate results in SQL?", QuestionType.ShortAnswer, "Aggregations", "`HAVING` filters groups created by `GROUP BY`.", Array.Empty<(string, bool)>(), "HAVING")
            }),
            ["postgresql"] = ("PostgreSQL, CTEs & JSONB", "Window functions, JSONB indexing, and MVCC.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which PostgreSQL index type is best suited for querying inside `JSONB` documents?", QuestionType.MultipleChoice, "Indexing", "GIN (Generalized Inverted Index) efficiently indexes JSONB keys and values.", new[] { ("GIN", true), ("BRIN", false), ("Hash", false), ("Heap", false) }, null),
                ("PostgreSQL uses MVCC (Multi-Version Concurrency Control) so readers don't block writers.", QuestionType.TrueFalse, "Concurrency", "MVCC provides snapshot isolation without read locks blocking writes.", new[] { ("True", true), ("False", false) }, null),
                ("Which keyword defines a Common Table Expression (CTE) in PostgreSQL?", QuestionType.ShortAnswer, "CTEs", "The `WITH` clause defines CTEs.", Array.Empty<(string, bool)>(), "WITH")
            }),
            ["mongodb"] = ("MongoDB & Aggregation Pipelines", "Document modeling, BSON, indexes, and pipelines.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which aggregation stage filters documents before passing them to subsequent stages?", QuestionType.MultipleChoice, "Aggregation", "`$match` filters documents early and can leverage indexes.", new[] { ("$match", true), ("$group", false), ("$project", false), ("$unwind", false) }, null),
                ("MongoDB stores documents internally in BSON (Binary JSON) format.", QuestionType.TrueFalse, "Storage", "BSON extends JSON with rich types like ObjectId and Date.", new[] { ("True", true), ("False", false) }, null),
                ("Which field is automatically indexed as the unique primary key on every MongoDB document?", QuestionType.ShortAnswer, "Indexes", "`_id` is the mandatory unique primary key.", Array.Empty<(string, bool)>(), "_id")
            }),
            ["data-structures"] = ("Data Structures Mastery", "Arrays, stacks, queues, trees, heaps, and hash maps.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("What is the average time complexity of lookup in a Hash Table?", QuestionType.MultipleChoice, "Hash Tables", "With a good hash function, lookup is O(1) on average.", new[] { ("O(1)", true), ("O(log n)", false), ("O(n)", false), ("O(n log n)", false) }, null),
                ("A Stack follows FIFO (First-In, First-Out) ordering.", QuestionType.TrueFalse, "Linear Structures", "Stacks are LIFO (Last-In, First-Out); Queues are FIFO.", new[] { ("True", false), ("False", true) }, null),
                ("Which tree traversal visits Left -> Root -> Right?", QuestionType.ShortAnswer, "Trees", "In-order traversal visits Left, Root, then Right (sorted order in BST).", Array.Empty<(string, bool)>(), "In-order")
            }),
            ["algorithms"] = ("Algorithms & Complexity", "Sorting, binary search, DP, and graph traversal.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("What is the worst-case time complexity of Binary Search on a sorted array?", QuestionType.MultipleChoice, "Searching", "Binary search halves the search space each step: O(log n).", new[] { ("O(log n)", true), ("O(1)", false), ("O(n)", false), ("O(n^2)", false) }, null),
                ("Breadth-First Search (BFS) uses a Queue to explore neighbors level by level.", QuestionType.TrueFalse, "Graphs", "BFS uses a Queue; DFS uses a Stack/recursion.", new[] { ("True", true), ("False", false) }, null),
                ("Which sorting algorithm has guaranteed O(n log n) worst-case time complexity using divide-and-conquer?", QuestionType.ShortAnswer, "Sorting", "Merge Sort guarantees O(n log n) in all cases.", Array.Empty<(string, bool)>(), "Merge Sort")
            }),
            ["operating-systems"] = ("Operating Systems Internals", "Processes, threads, deadlocks, and virtual memory.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which condition is NOT one of Coffman's 4 necessary conditions for a deadlock?", QuestionType.MultipleChoice, "Deadlocks", "The 4 conditions are Mutual Exclusion, Hold & Wait, No Preemption, and Circular Wait.", new[] { ("Preemptive Scheduling", true), ("Mutual Exclusion", false), ("Circular Wait", false), ("Hold and Wait", false) }, null),
                ("Threads within the same process share the same address space and heap memory.", QuestionType.TrueFalse, "Concurrency", "Threads share process heap/code while keeping separate stacks and registers.", new[] { ("True", true), ("False", false) }, null),
                ("What hardware component translates virtual memory addresses to physical addresses?", QuestionType.ShortAnswer, "Memory", "The MMU (Memory Management Unit) performs virtual-to-physical translation.", Array.Empty<(string, bool)>(), "MMU")
            }),
            ["computer-networks"] = ("Computer Networks & TCP/IP", "OSI model, TCP vs UDP, DNS, HTTP, and TLS.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which transport protocol provides reliable, ordered, connection-oriented delivery?", QuestionType.MultipleChoice, "Transport Layer", "TCP uses sequence numbers, ACKs, and a 3-way handshake for reliability.", new[] { ("TCP", true), ("UDP", false), ("ICMP", false), ("ARP", false) }, null),
                ("DNS translates human-readable domain names into IP addresses.", QuestionType.TrueFalse, "Application Layer", "DNS resolves hostnames to IPv4/IPv6 addresses.", new[] { ("True", true), ("False", false) }, null),
                ("Which port number does HTTPS use by default?", QuestionType.ShortAnswer, "Ports & Security", "HTTPS listens on TCP port 443 by default.", Array.Empty<(string, bool)>(), "443")
            }),
            ["dbms"] = ("DBMS & Normalization", "ACID properties, normal forms, and concurrency.", DifficultyLevel.Intermediate, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which ACID property ensures that a transaction is either completely applied or completely rolled back?", QuestionType.MultipleChoice, "ACID", "Atomicity guarantees all-or-nothing execution.", new[] { ("Atomicity", true), ("Consistency", false), ("Isolation", false), ("Durability", false) }, null),
                ("Third Normal Form (3NF) eliminates transitive dependencies on non-key attributes.", QuestionType.TrueFalse, "Normalization", "3NF requires 2NF plus no transitive functional dependencies.", new[] { ("True", true), ("False", false) }, null),
                ("What constraint uniquely identifies each row in a relational table?", QuestionType.ShortAnswer, "Keys", "A Primary Key uniquely identifies each record.", Array.Empty<(string, bool)>(), "Primary Key")
            }),
            ["git-github"] = ("Git & GitHub Workflows", "Branching, merging, rebasing, and pull requests.", DifficultyLevel.Beginner, new (string, QuestionType, string, string, (string, bool)[], string?)[]
            {
                ("Which Git command creates a new branch and switches to it immediately?", QuestionType.MultipleChoice, "Branching", "`git checkout -b <name>` (or `git switch -c <name>`) creates and switches.", new[] { ("git checkout -b feature", true), ("git branch -d feature", false), ("git merge feature", false), ("git stash", false) }, null),
                ("`git fetch` downloads remote commits without automatically merging them into your current branch.", QuestionType.TrueFalse, "Remotes", "`git fetch` updates remote-tracking branches safely; `git pull` fetches + merges.", new[] { ("True", true), ("False", false) }, null),
                ("Which Git command temporarily saves uncommitted working tree changes?", QuestionType.ShortAnswer, "Working Tree", "`git stash` shelves dirty changes.", Array.Empty<(string, bool)>(), "git stash")
            })
        };

        var result = new List<Assessment>();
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
                PassingPercentage = 70,
                IsAIGenerated = false,
                IsPublished = true
            };

            int qIdx = 1;
            foreach (var q in spec.Questions)
            {
                var question = new AssessmentQuestion
                {
                    QuestionText = q.Q,
                    QuestionType = q.T,
                    Difficulty = spec.Diff,
                    Topic = q.Topic,
                    Explanation = q.Exp,
                    CorrectShortAnswer = q.Short,
                    OrderIndex = qIdx++,
                    Points = 1
                };
                int oIdx = 1;
                foreach (var opt in q.Opts)
                {
                    question.Options.Add(new QuestionOption { OptionText = opt.Opt, IsCorrect = opt.Ok, OrderIndex = oIdx++ });
                }
                assessment.Questions.Add(question);
            }
            result.Add(assessment);
        }

        return result;
    }
}
