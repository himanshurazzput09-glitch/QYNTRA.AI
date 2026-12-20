using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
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
builder.Services.AddScoped<ISandboxedCodeRunner, SandboxedCodeRunner>();
builder.Services.AddScoped<ICertificatePdfService, CertificatePdfService>();

builder.Services.AddControllers();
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
                ALTER TABLE InternshipEnrollments ADD DeletedAt DATETIME2 NULL;");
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
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "Healthy", service = "QYNTRA AI API", timestamp = DateTime.UtcNow }));
app.MapControllers();

app.Run();
