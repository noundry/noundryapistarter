using System.Data;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi;
using Npgsql;
using RazorHelpers;
using Scalar.AspNetCore;
using Noundry.Tuxedo.Bowtie.Core;
using NoundryAPIStarter.Api.Endpoints;
using NoundryAPIStarter.Api.Middleware;
using NoundryAPIStarter.Core.Interfaces;
using NoundryAPIStarter.Core.Models;
using NoundryAPIStarter.Core.Services;
using Serilog;
using BowtieDI = Noundry.Tuxedo.Bowtie.Extensions.ServiceCollectionExtensions;

// Bootstrap Serilog for startup logging
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting NoundryAPIStarter API...");

    var builder = WebApplication.CreateBuilder(args);

    // Serilog
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .WriteTo.Console());

    // Database
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? Environment.GetEnvironmentVariable("DATABASE_URL")
        ?? Environment.GetEnvironmentVariable("DATABASE_CONNECTION_STRING")
        ?? throw new InvalidOperationException("No database connection string found. Set ConnectionStrings:DefaultConnection, DATABASE_URL, or DATABASE_CONNECTION_STRING.");

    var dataSource = NpgsqlDataSource.Create(connectionString);
    builder.Services.AddSingleton(dataSource);
    builder.Services.AddScoped<IDbConnection>(_ => dataSource.OpenConnection());

    // Bowtie migrations
    BowtieDI.AddBowtie(builder.Services);

    // Application services
    builder.Services.AddScoped<IUserService, UserService>();

    // Rate limiting
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy("api", context =>
        {
            var apiKey = context.Request.Headers["X-Api-Key"].FirstOrDefault()
                ?? context.Connection.RemoteIpAddress?.ToString()
                ?? "anonymous";

            return RateLimitPartition.GetTokenBucketLimiter(apiKey, _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = 100,
                ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                TokensPerPeriod = 100,
                AutoReplenishment = true,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
        });
    });

    // CORS
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
        {
            if (builder.Environment.IsDevelopment())
            {
                policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
            }
            else
            {
                var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
                policy.WithOrigins(origins).AllowAnyMethod().AllowAnyHeader().AllowCredentials();
            }
        });
    });

    // OpenAPI with Scalar
    builder.Services.AddOpenApi("v1", options =>
    {
        options.AddDocumentTransformer((document, context, ct) =>
        {
            document.Info = new OpenApiInfo
            {
                Title = "NoundryAPIStarter API",
                Version = "v1",
                Description = "Production-ready API starter template with Noundry tooling"
            };
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes!["ApiKey"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Header,
                Name = "X-Api-Key",
                Description = "API key for authentication"
            };
            document.Security!.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("ApiKey")] = []
            });
            return Task.CompletedTask;
        });
    });

    // Response compression
    builder.Services.AddResponseCompression(options => options.EnableForHttps = true);

    // RazorHelpers
    builder.Services.AddRazorHelpers();

    // Sanquhar email (uncomment and configure when ready)
    // builder.Services.AddSanquhar(builder.Configuration);

    // AuthNZ OAuth (uncomment and configure when ready)
    // TODO: Add OAuth configuration section to appsettings.json
    // builder.Services.AddNoundryOAuth(builder.Configuration);

    // Health checks
    builder.Services.AddHealthChecks();

    var app = builder.Build();

    // Run Bowtie database migrations
    var synchronizer = app.Services.GetRequiredService<DatabaseSynchronizer>();
    var forceMigrations = app.Environment.IsDevelopment() ||
        Environment.GetEnvironmentVariable("FORCE_MIGRATIONS") == "true";

    await synchronizer.SynchronizeAsync(
        assemblyPath: typeof(User).Assembly.Location,
        connectionString: connectionString,
        provider: DatabaseProvider.PostgreSQL,
        defaultSchema: "public",
        dryRun: false,
        outputFile: null,
        force: forceMigrations);

    // Security headers
    app.Use(async (context, next) =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
        context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

        if (!context.Request.Host.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.Headers.StrictTransportSecurity = "max-age=31536000; includeSubDomains";
        }

        await next();
    });

    app.UseSerilogRequestLogging();
    app.UseCors();
    app.UseRateLimiter();
    app.UseResponseCompression();

    // Scalar API documentation
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options
            .WithTitle("NoundryAPIStarter API")
            .WithTheme(ScalarTheme.Saturn)
            .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });

    // API key middleware
    app.UseMiddleware<ApiKeyMiddleware>();

    // Global exception handler
    app.UseExceptionHandler(error => error.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { success = false, message = "An unexpected error occurred." });
    }));

    // Map endpoints
    app.MapGroup("/api/v1/users")
        .WithTags("Users")
        .RequireRateLimiting("api")
        .MapUserEndpoints();

    // Health check
    app.MapHealthChecks("/health");

    // Root redirect to Scalar docs
    app.MapGet("/", () => Results.Redirect("/scalar/v1")).ExcludeFromDescription();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
