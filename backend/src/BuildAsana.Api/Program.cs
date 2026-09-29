using System.Text.Json.Serialization;
using BuildAsana.Api;
using BuildAsana.Application.Abstractions;
using BuildAsana.Application.Security;
using BuildAsana.Application.Work;
using BuildAsana.Infrastructure;
using Microsoft.AspNetCore.Http.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins")
        .GetChildren()
        .Select(origin => origin.Value)
        .Where(origin => !string.IsNullOrWhiteSpace(origin))
        .Cast<string>()
        .ToArray();

    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins.Length == 0 ? ["http://localhost:5173"] : allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IAccessPolicy, AccessPolicy>();
builder.Services.AddScoped<IWorkManagementService, WorkManagementService>();
builder.Services.AddSingleton<IWorkManagementRepository, InMemoryWorkManagementRepository>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("Frontend");

app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Ok(new
{
    service = "BuildAsana API",
    status = "ready",
    docs = "See README.md for architecture and endpoint examples."
}));

var work = app.MapGroup("/api/work").WithTags("Work");

work.MapGet("/members", async (IWorkManagementService service, CancellationToken cancellationToken) =>
    Results.Ok(await service.ListMembersAsync(cancellationToken)));

work.MapGet("/projects", async (IWorkManagementService service, CancellationToken cancellationToken) =>
    Results.Ok(await service.ListProjectsAsync(cancellationToken)));

work.MapPost("/projects", async (HttpContext context, IWorkManagementService service, CreateProjectRequest request, CancellationToken cancellationToken) =>
    (await service.CreateProjectAsync(context.ToCurrentUser(), request, cancellationToken)).ToHttpResult());

work.MapGet("/tasks", async (Guid? projectId, IWorkManagementService service, CancellationToken cancellationToken) =>
    Results.Ok(await service.ListTasksAsync(projectId, cancellationToken)));

work.MapPost("/tasks", async (HttpContext context, IWorkManagementService service, CreateTaskRequest request, CancellationToken cancellationToken) =>
    (await service.CreateTaskAsync(context.ToCurrentUser(), request, cancellationToken)).ToHttpResult());

work.MapPatch("/tasks/{taskId:guid}/status", async (HttpContext context, Guid taskId, IWorkManagementService service, UpdateTaskStatusRequest request, CancellationToken cancellationToken) =>
    (await service.UpdateTaskStatusAsync(context.ToCurrentUser(), taskId, request, cancellationToken)).ToHttpResult());

work.MapPost("/tasks/{taskId:guid}/comments", async (HttpContext context, Guid taskId, IWorkManagementService service, AddCommentRequest request, CancellationToken cancellationToken) =>
    (await service.AddCommentAsync(context.ToCurrentUser(), taskId, request, cancellationToken)).ToHttpResult());

work.MapGet("/goals", async (IWorkManagementService service, CancellationToken cancellationToken) =>
    Results.Ok(await service.ListGoalsAsync(cancellationToken)));

work.MapPost("/goals", async (HttpContext context, IWorkManagementService service, CreateGoalRequest request, CancellationToken cancellationToken) =>
    (await service.CreateGoalAsync(context.ToCurrentUser(), request, cancellationToken)).ToHttpResult());

work.MapPatch("/goals/{goalId:guid}/progress", async (HttpContext context, Guid goalId, IWorkManagementService service, UpdateGoalProgressRequest request, CancellationToken cancellationToken) =>
    (await service.UpdateGoalProgressAsync(context.ToCurrentUser(), goalId, request, cancellationToken)).ToHttpResult());

work.MapGet("/automations", async (Guid? projectId, IWorkManagementService service, CancellationToken cancellationToken) =>
    Results.Ok(await service.ListAutomationRulesAsync(projectId, cancellationToken)));

work.MapPost("/automations", async (HttpContext context, IWorkManagementService service, CreateAutomationRuleRequest request, CancellationToken cancellationToken) =>
    (await service.CreateAutomationRuleAsync(context.ToCurrentUser(), request, cancellationToken)).ToHttpResult());

work.MapGet("/dashboard", async (IWorkManagementService service, CancellationToken cancellationToken) =>
    Results.Ok(await service.GetDashboardAsync(cancellationToken)));

work.MapGet("/audit", async (IWorkManagementService service, CancellationToken cancellationToken) =>
    Results.Ok(await service.ListAuditEventsAsync(cancellationToken)));

app.Run();

public partial class Program { }
