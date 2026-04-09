using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using StackExchange.Redis;
using ShareholderVoting.Api.Common;
using ShareholderVoting.Api.Configuration;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Health;
using ShareholderVoting.Api.Hubs;
using ShareholderVoting.Api.OpenApi;
using ShareholderVoting.Api.Services;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<TicketTokenOptions>(builder.Configuration.GetSection("TicketToken"));
builder.Services.Configure<RedisOptions>(builder.Configuration.GetSection("Redis"));
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection("Cors"));
builder.Services.Configure<SeedAdminOptions>(builder.Configuration.GetSection("SeedAdmin"));
builder.Services.Configure<PlatformOptions>(builder.Configuration.GetSection("Platform"));
builder.Services.Configure<RateLimitOptions>(builder.Configuration.GetSection("RateLimit"));
builder.Services.Configure<NotificationOptions>(builder.Configuration.GetSection("Notification"));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.Configure<SmsOptions>(builder.Configuration.GetSection("Sms"));
builder.Services.Configure<SampleDataOptions>(builder.Configuration.GetSection("SampleData"));
builder.Services.Configure<RealtimeOptions>(builder.Configuration.GetSection("Realtime"));

var redisOptions = builder.Configuration.GetSection("Redis").Get<RedisOptions>() ?? new RedisOptions();
var realtimeOptions = builder.Configuration.GetSection("Realtime").Get<RealtimeOptions>() ?? new RealtimeOptions();

builder.Services.AddDbContext<VotingDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("VotingDb"))
        .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
var signalRBuilder = builder.Services.AddSignalR();
if (redisOptions.Enabled && realtimeOptions.UseRedisBackplane)
{
    signalRBuilder.AddStackExchangeRedis(redisOptions.ConnectionString, options =>
    {
        options.Configuration.ChannelPrefix = RedisChannel.Literal(redisOptions.InstanceName);
    });
}
builder.Services.AddHealthChecks()
    .AddDbContextCheck<VotingDbContext>("sqlserver", tags: ["ready"])
    .AddCheck<RedisDependencyHealthCheck>("redis", tags: ["ready"])
    .AddCheck<SignalRDependencyHealthCheck>("signalr", tags: ["ready"]);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Shareholder Voting API",
        Version = "v1",
        Description = "Backend phase 1 cho he thong DHCD: auth, meeting, snapshot, ticket, check-in, dashboard."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhap JWT Bearer token de test admin/protected APIs."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    }

    options.SchemaFilter<ExamplesSchemaFilter>();
    options.OperationFilter<DefaultErrorResponsesOperationFilter>();
});

var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = signingKey,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrWhiteSpace(accessToken) && path.StartsWithSegments("/hubs/dashboard"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

var corsOptions = builder.Configuration.GetSection("Cors").Get<CorsOptions>() ?? new CorsOptions();
builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy =>
    {
        var origins = corsOptions.AllowedOrigins.Count == 0
            ? ["http://localhost:5173"]
            : corsOptions.AllowedOrigins.ToArray();

        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var rateLimitOptions = builder.Configuration.GetSection("RateLimit").Get<RateLimitOptions>() ?? new RateLimitOptions();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rateLimitOptions.PermitLimit,
                Window = TimeSpan.FromSeconds(rateLimitOptions.WindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

if (redisOptions.Enabled)
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisOptions.ConnectionString;
        options.InstanceName = redisOptions.InstanceName;
    });
    builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
        ConnectionMultiplexer.Connect(redisOptions.ConnectionString));
}
else
{
    builder.Services.AddDistributedMemoryCache();
    builder.Services.AddSingleton<IConnectionMultiplexer>(_ => null!);
}

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<MeetingService>();
builder.Services.AddScoped<SnapshotService>();
builder.Services.AddScoped<TicketService>();
builder.Services.AddScoped<CheckinService>();
builder.Services.AddScoped<ResolutionService>();
builder.Services.AddScoped<VoteService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<QuorumService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<AuditQueryService>();
builder.Services.AddScoped<ExportService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<SignalRService>();
builder.Services.AddScoped<IdempotencyService>();
builder.Services.AddScoped<ProxyAuthorizationService>();
builder.Services.AddScoped<InfrastructureService>();
builder.Services.AddSingleton<DistributedLockService>();
builder.Services.AddSingleton<PasswordHashService>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<TicketTokenService>();
builder.Services.AddSingleton<WorkflowPolicyService>();
builder.Services.AddHttpClient(nameof(NotificationService));
builder.Services.AddHostedService<SeedDataHostedService>();
builder.Services.AddHostedService<SampleScenarioSeederHostedService>();

var app = builder.Build();

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (AppException ex)
    {
        context.Response.StatusCode = ex.StatusCode;
        await context.Response.WriteAsJsonAsync(
            new ApiErrorEnvelope(new ApiErrorBody(ex.Code, ex.Message, context.TraceIdentifier)));
    }
    catch (Exception)
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(
            new ApiErrorEnvelope(new ApiErrorBody("INTERNAL_SERVER_ERROR", "Unexpected server error.", context.TraceIdentifier)));
    }
});

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Shareholder Voting API v1");
    options.DocumentTitle = "Shareholder Voting API";
    options.RoutePrefix = "swagger";
    options.DisplayRequestDuration();
});
app.UseCors("frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/swagger"));
app.MapGet("/api", () => Results.Ok(new
{
    name = "Shareholder Voting API",
    status = "ready",
    swagger = "/swagger",
    openApi = "/swagger/v1/swagger.json"
}));

app.MapControllers();
app.MapHub<DashboardHub>("/hubs/dashboard");
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = WriteHealthResponseAsync
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = WriteHealthResponseAsync
});

if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]) &&
    string.IsNullOrWhiteSpace(builder.Configuration["ASPNETCORE_URLS"]) &&
    !app.Urls.Any())
{
    app.Urls.Add("http://localhost:5240");
}

app.Run();

static Task WriteHealthResponseAsync(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";
    var payload = new
    {
        status = report.Status.ToString(),
        checks = report.Entries.Select(entry => new
        {
            name = entry.Key,
            status = entry.Value.Status.ToString(),
            description = entry.Value.Description,
            durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 2)
        }),
        totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2)
    };

    return context.Response.WriteAsync(JsonSerializer.Serialize(payload));
}

public partial class Program;
