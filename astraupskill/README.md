# BuildAsana validation course

This course follows the bounded repair in this repository's work-management service. It covers enum validation, project/owner reference integrity, candidate-first task planning, accurate automation audit events, an actual HTTP invalid-status check, and the small frontend build repairs needed to make the existing Vite shell compile. Start with [the map](01-CODEBASE-MAP.md), then read the concepts and worked change before attempting [practice](05-PRACTICE.md). [Verification](VERIFICATION.md) records the finite commands and their honest limits.


## Prerequisites and glossary

**Prerequisites.** You should be able to read C# classes and `async`/`await` and follow a React component that uses `useState`/`useEffect`. No EF Core, DDD or xUnit experience is assumed. Note up front what this project does *not* teach: persistence is an in-memory dictionary, so transactions and SQL appear only as the "what this would become" sections in chapter 02. The `.netvg` course in this workspace covers `Result<T>`, enum validation and the mock-fallback question on a smaller surface first.

**What you need installed.**

| Tool | Version used | Unlocks |
|---|---|---|
| .NET SDK 10.x (10.0.302 here) | application projects target `net8.0`; the test project targets `net10.0` | `dotnet build`, `dotnet test` (11 xUnit cases, 3 of them HTTP) |
| Node 20+/22 and npm | | `npm ci` + `npm run build` + `npm run lint` in `frontend/` (a compile check, **not** a test) and `npm run dev` |

No database server, no Docker, no Python. There is no frontend test runner in this project, so every frontend claim is source-reviewed or hand-run.

**Time estimate (about 4-5 hours, two sittings).**

| Chapter | Estimate |
|---|---|
| 01 Codebase map | 20 min |
| 02 Concepts (incl. fallbacks and the EF Core section) | 55 min |
| 03 Worked change | 40 min |
| 04 Testing and debugging | 45 min |
| 05 Practice (9 exercises + red-first lab) | 90 min |
| 06 Solutions and review | 30 min |
| 07 Trace lab | 30 min |
| VERIFICATION | 10 min |

**Glossary.**

| Term | What it means here | Where in this project |
|---|---|---|
| **Domain / application layer** | `BuildAsana.Domain` holds the rules and throws when they are broken (a programming error); `BuildAsana.Application` orchestrates a use case and returns `Result<T>` when the *user* got something wrong (bound for a 400). Knowing which layer you are in tells you whether to throw or to return. | `backend/src/BuildAsana.Domain/Work/` versus `Application/Work/WorkManagementService.cs` |
| **`Result<T>`** | Success-or-error return type for expected failures. Not for bugs and not for infrastructure outages, which stay as exceptions. | `backend/src/BuildAsana.Domain/Common/Result.cs` |
| **Enum is just an integer** | `(TaskStatus)999` is a legal C# value and JSON `999` binds to it happily. `Enum.IsDefined` is what makes "it compiled" mean "it is a real status". | `Enum.IsDefined(request.Status)` in `Application/Work/WorkManagementService.cs` |
| **Candidate-first / materialise before you mutate** | Build the complete new value (`.ToArray()`) *before* assigning any field, so a failure halfway through leaves the object as it was. | the normalised tags built before `_tags.Clear()` in `Domain/Work/WorkTask.cs` |
| **Deferred execution** | A LINQ chain or `yield return` iterator does nothing until enumerated; the exception happens at the `.ToArray()`, not at the `.Select(...)`. | the `.ToArray()` on the tag projection in `WorkTask.Plan` |
| **Audit event** | A durable record of who did what. The delivered bug wrote `automation.executed` even when no branch ran — "an audit log that lies is worse than none". | `AuditAsync(user, "automation.executed", ...)` in `WorkManagementService.cs`, `Domain/Work/AuditEvent.cs` |
| **Optimistic update** | Showing the result of a write before the server confirms it. Legitimate only if you roll it back and say so when the write fails. | `applyLocalStatusChange` used before `changeTaskStatus` in `frontend/src/App.tsx` |
| **Mock fallback** | Returning invented sample data when a call fails. Fine for a labelled read-only view, never for a write. See chapter 02. | `source: "mock"` in `frontend/src/lib/api.ts`, data from `lib/mockData.ts` |
| **`WebApplicationFactory<Program>`** | The standard .NET tool that boots your real API in-process for tests and hands you an `HttpClient`. No port, no child process. | `backend/tests/BuildAsana.Application.Tests/WorkApiEndpointTests.cs` |
| **`IClassFixture<T>`** | xUnit's way of building one expensive object per test class and injecting it into the constructor. | the class declaration of `WorkApiEndpointTests` |
| **In-memory repository** | A `Dictionary` standing in for a database. It has no transactions, no foreign keys and no concurrency tokens; chapter 02 says what each of those would be. | `backend/src/BuildAsana.Infrastructure/InMemoryWorkManagementRepository.cs` |
| **`X-Role` header** | The demo's stand-in for authentication. It is a teaching device, not a security boundary: anyone can send `X-Role: Admin`. | `ToCurrentUser` in `backend/src/BuildAsana.Api/HttpExtensions.cs` |

The README introduces the course; the other eight chapters are:

1. [Codebase map](01-CODEBASE-MAP.md)
2. [Concepts](02-CONCEPTS.md)
3. [Worked change](03-WORKED-CHANGE.md)
4. [Testing and debugging](04-TESTING-AND-DEBUGGING.md)
5. [Practice](05-PRACTICE.md)
6. [Solutions and review](06-SOLUTIONS-AND-REVIEW.md)
7. [Trace lab](07-TRACE-LAB.md)
8. [Verification](VERIFICATION.md)

The original repository already had a broad `docs/upskill` course; it remains unchanged. This focused course links directly to active files: [`WorkTask.cs`](../backend/src/BuildAsana.Domain/Work/WorkTask.cs), [`AutomationRule.cs`](../backend/src/BuildAsana.Domain/Work/AutomationRule.cs), [`WorkManagementService.cs`](../backend/src/BuildAsana.Application/Work/WorkManagementService.cs), [`Program.cs`](../backend/src/BuildAsana.Api/Program.cs), and [`WorkManagementServiceTests.cs`](../backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs). Exact originals are under `snapshots/`.

The backend is an ASP.NET net8.0 solution, tested here on the installed .NET 10 runtime with `DOTNET_ROLL_FORWARD=Major`. The in-memory repository is intentionally a demo repository with shared object references and demo `X-Actor-Id`/`X-Role` headers. The test suite proves service and loopback HTTP behavior, but it does not establish database transactions, durable concurrency, real authentication, or external webhooks. The three enum actions that have no execution branch remain rejected for new rules; the seeded demo contains only the supported approval action.

Keep the distinction between an expected client failure and an unexpected infrastructure failure. `Result<T>.Failure` is appropriate for a bad enum or missing reference; an actual repository outage should still throw and be handled by the host. The exercises ask you to preserve that distinction while learning how domain guards, application policy, and minimal API binding work together.

Every chapter favors evidence over assumptions.
