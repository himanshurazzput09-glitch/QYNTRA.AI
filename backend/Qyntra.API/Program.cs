using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Qyntra.API.Hubs;
using Qyntra.API.Middleware;
using Qyntra.Application.Interfaces;
using Qyntra.Domain.Entities;
using Qyntra.Infrastructure.Data;
using Qyntra.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Database & Identity
builder.Services.AddDbContext<QyntraDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
           .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning)));

builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 8;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<QyntraDbContext>()
.AddDefaultTokenProviders();

// 2. JWT Authentication
var jwtSection = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSection["SecretKey"] ?? throw new InvalidOperationException("Jwt:SecretKey missing.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSection["Issuer"],
        ValidAudience = jwtSection["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ClockSkew = TimeSpan.FromMinutes(1)
    };
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/connect"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// 3. Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("auth", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 30;
        opt.QueueLimit = 2;
    });
    options.AddFixedWindowLimiter("tutor", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 25;
        opt.QueueLimit = 2;
    });
    options.AddFixedWindowLimiter("connect", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 60;
        opt.QueueLimit = 4;
    });
});

// 4. CORS
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[] { "http://localhost:3000" };
builder.Services.AddCors(options =>
{
    options.AddPolicy("QyntraCors", policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

// 5. Application & Infrastructure Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<IEmailService, SmtpEmailService>();
builder.Services.AddHttpClient<IGeminiAIService, GeminiAIService>();
builder.Services.AddHttpClient<ITutorService, TutorService>(c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddHttpClient<ICommunicationCoachService, CommunicationCoachService>(c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddScoped<ISandboxedCodeRunner, SandboxedCodeRunner>();
builder.Services.AddScoped<ICertificatePdfService, CertificatePdfService>();

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "QYNTRA AI API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT Bearer token"
    });
});

var app = builder.Build();

// 6. Seed Database on Startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = services.GetRequiredService<QyntraDbContext>();
        await db.Database.ExecuteSqlRawAsync(@"
            IF OBJECT_ID('InternshipEnrollments', 'U') IS NULL
            CREATE TABLE InternshipEnrollments (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                UserId UNIQUEIDENTIFIER NOT NULL,
                Track NVARCHAR(256) NOT NULL,
                DurationMonths INT NOT NULL,
                DurationDays INT NOT NULL,
                StartDate DATETIME2 NOT NULL,
                TargetEndDate DATETIME2 NOT NULL,
                Status NVARCHAR(50) NOT NULL,
                ProjectTitle NVARCHAR(256) NULL,
                ProjectUrl NVARCHAR(512) NULL,
                ProjectSummary NVARCHAR(MAX) NULL,
                CertificateId UNIQUEIDENTIFIER NULL,
                CompletedAt DATETIME2 NULL,
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );
            IF COL_LENGTH('InternshipEnrollments', 'DeletedAt') IS NULL
                ALTER TABLE InternshipEnrollments ADD DeletedAt DATETIME2 NULL;

            IF OBJECT_ID('TutorConversations', 'U') IS NULL
            CREATE TABLE TutorConversations (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                UserId UNIQUEIDENTIFIER NOT NULL,
                Title NVARCHAR(160) NOT NULL,
                Mode NVARCHAR(40) NOT NULL DEFAULT 'learn',
                Language NVARCHAR(20) NOT NULL DEFAULT 'hinglish',
                Difficulty NVARCHAR(30) NOT NULL DEFAULT 'beginner',
                Subject NVARCHAR(120) NULL,
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );

            IF OBJECT_ID('TutorMessages', 'U') IS NULL
            CREATE TABLE TutorMessages (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                ConversationId UNIQUEIDENTIFIER NOT NULL,
                Role NVARCHAR(20) NOT NULL,
                Content NVARCHAR(MAX) NOT NULL,
                Mode NVARCHAR(40) NOT NULL DEFAULT 'learn',
                AttachmentName NVARCHAR(160) NULL,
                AttachmentMimeType NVARCHAR(80) NULL,
                AttachmentSizeBytes BIGINT NULL,
                HasImage BIT NOT NULL DEFAULT 0,
                IsError BIT NOT NULL DEFAULT 0,
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );

            IF OBJECT_ID('TutorLearningProgress', 'U') IS NULL
            CREATE TABLE TutorLearningProgress (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                UserId UNIQUEIDENTIFIER NOT NULL,
                Topic NVARCHAR(120) NOT NULL,
                QuestionsAsked INT NOT NULL DEFAULT 0,
                PracticeCompleted INT NOT NULL DEFAULT 0,
                PracticeCorrect INT NOT NULL DEFAULT 0,
                PracticeIncorrect INT NOT NULL DEFAULT 0,
                PracticeScore FLOAT NOT NULL DEFAULT 0,
                LastStudiedAt DATETIME2 NOT NULL,
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );

            IF OBJECT_ID('CommunicationSessions', 'U') IS NULL
            CREATE TABLE CommunicationSessions (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                UserId UNIQUEIDENTIFIER NOT NULL,
                Mode NVARCHAR(40) NOT NULL DEFAULT 'conversation',
                Topic NVARCHAR(160) NOT NULL,
                Level NVARCHAR(30) NOT NULL DEFAULT 'beginner',
                Language NVARCHAR(20) NOT NULL DEFAULT 'hinglish',
                Status NVARCHAR(30) NOT NULL DEFAULT 'Active',
                DurationSeconds INT NOT NULL DEFAULT 0,
                TurnsCount INT NOT NULL DEFAULT 0,
                VocabularyCount INT NOT NULL DEFAULT 0,
                GrammarEstimateAvg FLOAT NOT NULL DEFAULT 0,
                FeedbackSummary NVARCHAR(MAX) NULL,
                CompletedAt DATETIME2 NULL,
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );

            IF OBJECT_ID('CommunicationTurns', 'U') IS NULL
            CREATE TABLE CommunicationTurns (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                SessionId UNIQUEIDENTIFIER NOT NULL,
                Role NVARCHAR(20) NOT NULL,
                OriginalText NVARCHAR(MAX) NOT NULL,
                CorrectedText NVARCHAR(MAX) NULL,
                HasCorrection BIT NOT NULL DEFAULT 0,
                MistakeExplanation NVARCHAR(MAX) NULL,
                VocabularyTipsJson NVARCHAR(MAX) NULL,
                PracticeExamplesJson NVARCHAR(MAX) NULL,
                PronunciationTip NVARCHAR(MAX) NULL,
                FluencyNote NVARCHAR(MAX) NULL,
                NextExercise NVARCHAR(MAX) NULL,
                GrammarEstimate FLOAT NULL,
                WasVoiceInput BIT NOT NULL DEFAULT 0,
                WordCount INT NOT NULL DEFAULT 0,
                IsError BIT NOT NULL DEFAULT 0,
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );

            IF OBJECT_ID('ConnectUserSettings', 'U') IS NULL
            CREATE TABLE ConnectUserSettings (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                UserId UNIQUEIDENTIFIER NOT NULL UNIQUE,
                IsOnline BIT NOT NULL DEFAULT 0,
                LastSeenAt DATETIME2 NOT NULL,
                ShowLastSeen BIT NOT NULL DEFAULT 1,
                ShowOnlineStatus BIT NOT NULL DEFAULT 1,
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );
            IF COL_LENGTH('ConnectUserSettings', 'Handle') IS NULL
                ALTER TABLE ConnectUserSettings ADD Handle NVARCHAR(40) NULL;

            IF OBJECT_ID('ConnectConversations', 'U') IS NULL
            CREATE TABLE ConnectConversations (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                IsGroup BIT NOT NULL DEFAULT 0,
                GroupName NVARCHAR(120) NULL,
                GroupDescription NVARCHAR(400) NULL,
                GroupAvatarUrl NVARCHAR(512) NULL,
                CreatedByUserId UNIQUEIDENTIFIER NOT NULL,
                LastMessageText NVARCHAR(512) NULL,
                LastMessageAt DATETIME2 NULL,
                LastMessageSenderId UNIQUEIDENTIFIER NULL,
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );

            IF OBJECT_ID('ConnectParticipants', 'U') IS NULL
            CREATE TABLE ConnectParticipants (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                ConversationId UNIQUEIDENTIFIER NOT NULL,
                UserId UNIQUEIDENTIFIER NOT NULL,
                Role NVARCHAR(30) NOT NULL DEFAULT 'Member',
                IsPinned BIT NOT NULL DEFAULT 0,
                IsArchived BIT NOT NULL DEFAULT 0,
                LastDeliveredAt DATETIME2 NULL,
                LastReadAt DATETIME2 NULL,
                JoinedAt DATETIME2 NOT NULL,
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );

            IF OBJECT_ID('ConnectMessages', 'U') IS NULL
            CREATE TABLE ConnectMessages (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                ConversationId UNIQUEIDENTIFIER NOT NULL,
                SenderId UNIQUEIDENTIFIER NOT NULL,
                Content NVARCHAR(MAX) NOT NULL,
                MessageType NVARCHAR(30) NOT NULL DEFAULT 'text',
                AttachmentUrl NVARCHAR(512) NULL,
                AttachmentName NVARCHAR(256) NULL,
                AttachmentMimeType NVARCHAR(120) NULL,
                AttachmentSizeBytes BIGINT NULL,
                ReplyToMessageId UNIQUEIDENTIFIER NULL,
                IsForwarded BIT NOT NULL DEFAULT 0,
                IsEdited BIT NOT NULL DEFAULT 0,
                EditedAt DATETIME2 NULL,
                IsDeletedForEveryone BIT NOT NULL DEFAULT 0,
                ReactionsJson NVARCHAR(MAX) NOT NULL DEFAULT '{}',
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );

            IF OBJECT_ID('ConnectBlockedUsers', 'U') IS NULL
            CREATE TABLE ConnectBlockedUsers (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                BlockerUserId UNIQUEIDENTIFIER NOT NULL,
                BlockedUserId UNIQUEIDENTIFIER NOT NULL,
                Reason NVARCHAR(300) NULL,
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );

            IF OBJECT_ID('ConnectReports', 'U') IS NULL
            CREATE TABLE ConnectReports (
                Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                ReporterUserId UNIQUEIDENTIFIER NOT NULL,
                ReportedUserId UNIQUEIDENTIFIER NULL,
                ConversationId UNIQUEIDENTIFIER NULL,
                MessageId UNIQUEIDENTIFIER NULL,
                Reason NVARCHAR(600) NOT NULL,
                CreatedAt DATETIME2 NOT NULL,
                UpdatedAt DATETIME2 NOT NULL,
                IsDeleted BIT NOT NULL DEFAULT 0,
                DeletedAt DATETIME2 NULL
            );");
        // Ensure ConnectUserSettings & Handle column exist independently of the batch above
        try
        {
            await db.Database.ExecuteSqlRawAsync(@"
                IF OBJECT_ID('ConnectUserSettings', 'U') IS NULL
                CREATE TABLE ConnectUserSettings (
                    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                    UserId UNIQUEIDENTIFIER NOT NULL UNIQUE,
                    Handle NVARCHAR(40) NULL,
                    IsOnline BIT NOT NULL DEFAULT 0,
                    LastSeenAt DATETIME2 NOT NULL,
                    ShowLastSeen BIT NOT NULL DEFAULT 1,
                    ShowOnlineStatus BIT NOT NULL DEFAULT 1,
                    CreatedAt DATETIME2 NOT NULL,
                    UpdatedAt DATETIME2 NOT NULL,
                    IsDeleted BIT NOT NULL DEFAULT 0,
                    DeletedAt DATETIME2 NULL
                );
                IF COL_LENGTH('ConnectUserSettings', 'Handle') IS NULL
                    ALTER TABLE ConnectUserSettings ADD Handle NVARCHAR(40) NULL;");
        }
        catch (Exception ex2)
        {
            logger.LogWarning(ex2, "Standalone ConnectUserSettings.Handle check warning.");
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        await DatabaseSeeder.SeedAsync(db, userManager, roleManager);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database migration/seeding failed on startup. Check ConnectionStrings:DefaultConnection.");
    }
}

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "QYNTRA AI API v1"));
}

app.UseCors("QyntraCors");
app.UseStaticFiles();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "Healthy", service = "QYNTRA AI API", timestamp = DateTime.UtcNow }));
app.MapControllers();
app.MapHub<ConnectHub>("/hubs/connect");

app.Run();
