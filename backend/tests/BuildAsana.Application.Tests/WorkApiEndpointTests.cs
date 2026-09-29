using System.Net;
using System.Net.Http.Json;
using BuildAsana.Application.Work;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace BuildAsana.Application.Tests;

/// <summary>
/// HTTP-level checks that run the real ASP.NET Core pipeline in-process.
/// <see cref="WebApplicationFactory{TEntryPoint}"/> boots the API's own Program.cs, wires an
/// in-memory transport and hands out an <see cref="HttpClient"/> pointed at it: no port, no
/// child process, no readiness polling, and the test fails with a real stack trace instead of a
/// timeout. This is the standard tool for endpoint tests in .NET; use it instead of spawning
/// `dotnet run`.
/// </summary>
public sealed class WorkApiEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public WorkApiEndpointTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task InvalidStatus_IsAClientFailure()
    {
        using var client = _factory.CreateClient();

        var tasks = await client.GetFromJsonAsync<WorkTaskDto[]>("/api/work/tasks");
        Assert.NotNull(tasks);
        Assert.NotEmpty(tasks!);

        using var response = await client.PatchAsJsonAsync(
            $"/api/work/tasks/{tasks![0].Id}/status",
            new { status = 999 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            "Task status is invalid",
            await response.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RejectedStatusPatch_LeavesTheTaskUnchanged()
    {
        using var client = _factory.CreateClient();

        var before = await client.GetFromJsonAsync<WorkTaskDto[]>("/api/work/tasks");
        var target = before![0];

        using var response = await client.PatchAsJsonAsync(
            $"/api/work/tasks/{target.Id}/status",
            new { status = 999 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var after = await client.GetFromJsonAsync<WorkTaskDto[]>("/api/work/tasks");
        var reloaded = Array.Find(after!, task => task.Id == target.Id);
        Assert.NotNull(reloaded);
        Assert.Equal(target.Status, reloaded!.Status);
        Assert.Equal(before.Length, after!.Length);
    }

    [Fact]
    public async Task Health_IsReachable()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
