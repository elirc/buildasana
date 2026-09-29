# 4. Testing and debugging

The xUnit suite starts with a seeded in-memory repository for service tests. Each test creates its own repository, which gives independent rules, tasks, goals, and audit lists. Count assertions are meaningful because the seed is nonempty and the before/after queries are separate reads. The repository's lock protects dictionary access, but returned entities are shared references; therefore the candidate-first domain test is needed to prove failed planning does not mutate the same object.

When debugging an enum failure, inspect both the incoming representation and the parsed value. A JSON number 999 may bind successfully to an enum cast, so a model-binding success is not a valid-domain success. Test both `(TaskStatus)999` and the string `"999"` where the path accepts strings. A case-insensitive named value such as `done` should pass only for MoveToStatus because `Enum.TryParse(..., true, ...)` is intentional.

For automation, inspect three independent facts: rule count, task state, and audit actions. A skipped rule must leave no `automation.executed`; a supported rule must change the expected field and append that action. The positive test creates a case-insensitive MoveToStatus rule, updates a task, and searches audit events for the rule id. The existing comment test proves CreateApproval still sets `RequiresApproval`.

For reference defects, queue a random owner or project id and assert both `Result.IsSuccess == false` and unchanged counts. A response error alone can hide a save that happened before validation. For permission defects, use `WorkspaceRole.Viewer` and assert task and audit counts remain unchanged. Access policy must run before repository mutation.

The HTTP tests run the real ASP.NET Core pipeline **in process** with `WebApplicationFactory<Program>`, the standard integration-testing tool for .NET. `WorkApiEndpointTests` implements `IClassFixture<WebApplicationFactory<Program>>`, so xUnit builds the host once for the class and each test calls `factory.CreateClient()`:

```csharp
public sealed class WorkApiEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public WorkApiEndpointTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task InvalidStatus_IsAClientFailure()
    {
        using var client = _factory.CreateClient();

        var tasks = await client.GetFromJsonAsync<WorkTaskDto[]>("/api/work/tasks");
        using var response = await client.PatchAsJsonAsync(
            $"/api/work/tasks/{tasks![0].Id}/status",
            new { status = 999 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Task status is invalid", await response.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);
    }
}
```

Two requirements make this work, and both are easy to forget when you set it up on a new project: the API project needs `public partial class Program { }` at the end of `Program.cs` (a top-level-statements program has no accessible entry-point type otherwise), and the test project needs a `PackageReference` to `Microsoft.AspNetCore.Mvc.Testing` plus a `ProjectReference` to the API project.

What this buys you over the previous approach — which started `dotnet run` as a child process on the hardcoded port 51937 and polled `/health` up to 40 times — is worth naming, because you will meet both shapes in real codebases:

| Child process on a fixed port | `WebApplicationFactory<Program>` |
|---|---|
| Fails if the port is in use, or if another test run is live | No port at all; an in-memory transport |
| Readiness is a polling loop with a timeout; a slow machine looks like a bug | The host is started synchronously; there is nothing to wait for |
| Needs a relative path walk (`".." x 5`) to find the project | Finds the entry assembly through the project reference |
| A server-side exception shows up as a 500 body or a hang | The exception surfaces in the test's own stack trace |
| Leaks processes when a test is cancelled | Disposed with the fixture |
| Cannot replace a dependency | `factory.WithWebHostBuilder(b => b.ConfigureServices(...))` swaps a repository, clock or gateway for a fake |

The suite therefore has three HTTP tests: the invalid-status 400, a state-preservation check that reloads the task list after the rejection and asserts the status and the task count are unchanged, and a `/health` smoke check.

One caveat recorded honestly: the API targets `net8.0`, and on a machine with only the .NET 10 runtime, running a `net8.0` test host under `DOTNET_ROLL_FORWARD=Major` mixes a .NET 10 `System.Text.Json` with the 8.0 `Microsoft.AspNetCore.TestHost`, which fails with `The PipeWriter 'ResponseBodyPipeWriter' does not implement PipeWriter.UnflushedBytes`. The test project therefore targets `net10.0` (it still references the `net8.0` application projects, which is allowed) and uses `Microsoft.AspNetCore.Mvc.Testing` 10.0.10, so `dotnet test` needs no roll-forward at all. On a machine with the .NET 8 runtime installed you can target `net8.0` with the matching 8.0.x package instead.

Frontend failures should be separated from product behavior. Missing `ImportMeta.env` types indicate a Vite declaration gap; icon prop errors indicate an over-narrow local type; Rollup subpath errors indicate tsconfig resolution. After fixing, run the finite build and lint. Do not add an `any` cast to hide a library type mismatch when `LucideIcon` expresses the actual contract.

An unexpected exception is a different test category. The service's `Result<T>` is for a known request problem, such as “Goal owner was not found.” A repository exception, cancellation, or process failure should not be converted into a made-up success. The ASP.NET host's exception middleware handles those failures. Keeping this distinction makes future persistence replacement safer because infrastructure errors remain visible to operations while user errors remain readable to clients.
