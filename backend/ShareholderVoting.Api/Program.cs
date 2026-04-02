using ShareholderVoting.Api.Contracts;
using ShareholderVoting.Api.Data;
using ShareholderVoting.Api.Hubs;
using ShareholderVoting.Api.Models;
using ShareholderVoting.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection("Admin"));
builder.Services.Configure<DataSourceOptions>(builder.Configuration.GetSection("DataSource"));
builder.Services.AddSignalR();
builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
builder.Services.AddSingleton<VotingService>();
builder.Services.AddHostedService<DatabaseBootstrapper>();
builder.Services.AddSingleton<IAdminUserRepository, SqlAdminUserRepository>();
builder.Services.AddSingleton<SqlVotingWorkflowRepository>();
builder.Services.AddSingleton<ISnapshotRepository>(provider =>
{
    var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DataSourceOptions>>().Value;
    return options.UseSqlRepository
        ? new SqlSnapshotRepository(
            provider.GetRequiredService<IConfiguration>(),
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DataSourceOptions>>())
        : new InMemorySnapshotRepository();
});

var app = builder.Build();

app.UseCors("frontend");

app.MapGet("/", () => Results.Ok(new { name = "Shareholder Voting API", status = "ready" }));

app.MapPost("/api/admin/login", (AdminLoginCommand command, VotingService service) =>
{
    var response = service.AdminLogin(command);
    return response is null ? Results.Unauthorized() : Results.Ok(response);
});

app.MapGet("/api/admin/dashboard", (HttpRequest request, VotingService service) =>
{
    var token = request.Headers["X-Admin-Token"].ToString();
    return service.IsAdminTokenValid(token)
        ? Results.Ok(service.BuildDashboard())
        : Results.Unauthorized();
});

app.MapGet("/api/admin/users", (HttpRequest request, VotingService service) =>
{
    var token = request.Headers["X-Admin-Token"].ToString();
    if (!service.CanManageUsers(token))
    {
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    }

    return Results.Ok(service.GetAdminUsers());
});

app.MapPost("/api/admin/users", (UpsertAdminUserCommand command, HttpRequest request, VotingService service) =>
{
    var token = request.Headers["X-Admin-Token"].ToString();
    if (!service.CanManageUsers(token))
    {
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    }

    return Results.Ok(service.UpsertAdminUser(command));
});

app.MapGet("/api/shareholder/access", (string meetingCode, string ticket, string token, VotingService service) =>
{
    var entry = service.BuildShareholderAccess(meetingCode, ticket, token);
    return entry is null ? Results.NotFound() : Results.Ok(entry);
});

app.MapGet("/api/admin/shareholder-access", (string meetingCode, string ticket, string token, HttpRequest request, VotingService service) =>
{
    var adminToken = request.Headers["X-Admin-Token"].ToString();
    if (!service.IsAdminTokenValid(adminToken))
    {
        return Results.Unauthorized();
    }

    var entry = service.BuildShareholderAccess(meetingCode, ticket, token);
    return entry is null ? Results.NotFound() : Results.Ok(entry);
});

app.MapPost("/api/admin/shareholder-access/approve", async (ApproveShareholderAccessCommand command, HttpRequest request, VotingService service) =>
{
    var adminToken = request.Headers["X-Admin-Token"].ToString();
    if (!service.CanOperateMeeting(adminToken))
    {
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    }

    var entry = service.ApproveShareholderAccess(command.MeetingCode, command.Ticket, command.MeetingToken);
    await service.NotifyDashboardUpdatedAsync();
    return entry is null ? Results.NotFound() : Results.Ok(entry);
});

app.MapPost("/api/check-in/{shareholderCode}", async (string shareholderCode, HttpRequest request, VotingService service) =>
{
    var token = request.Headers["X-Admin-Token"].ToString();
    if (!service.CanOperateMeeting(token))
    {
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    }

    var dashboard = service.CheckIn(shareholderCode);
    await service.NotifyDashboardUpdatedAsync();
    return Results.Ok(dashboard);
});

app.MapPost("/api/admin/vote", async (VoteCommand command, HttpRequest request, VotingService service) =>
{
    var token = request.Headers["X-Admin-Token"].ToString();
    if (!service.CanCastAdminVote(token))
    {
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    }

    var dashboard = service.CastVote(command);
    await service.NotifyDashboardUpdatedAsync();
    return Results.Ok(dashboard);
});

app.MapPost("/api/shareholder/vote", async (ShareholderVoteCommand command, VotingService service) =>
{
    var entry = service.CastShareholderVote(command);
    await service.NotifyDashboardUpdatedAsync();
    return entry is null ? Results.BadRequest() : Results.Ok(entry);
});

app.MapHub<DashboardHub>("/hubs/dashboard");

// Khong fix cung cong o app.Run nua.
// Neu Visual Studio / launchSettings cung cap URL thi uu tien URL do.
// Neu chay bang terminal truyen thang thi fallback ve 5238 de dong bo voi launchSettings va Vite proxy.
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]) &&
    string.IsNullOrWhiteSpace(builder.Configuration["ASPNETCORE_URLS"]) &&
    !app.Urls.Any())
{
    app.Urls.Add("http://localhost:5238");
}

app.Run();
