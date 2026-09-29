# System design follow-ups: scaling BuildAsana

Each answer starts from what the code does today and names the trade-off.

## Today's shape

```
  Browser (React 18 / Vite)
      |  fetch, headers: Content-Type, X-Role: Admin      frontend/src/lib/api.ts:56-64
      v
  ASP.NET Core minimal API, one process        backend/src/BuildAsana.Api/Program.cs
      |  MapGroup("/api/work")  :51            CORS "Frontend" :41   /health :43
      v
  WorkManagementService  (Scoped)              Program.cs:34
      |  1 policy  2 request validation  3 lookups  4 mutate  5 save  6 audit  7 automations
      v
  IWorkManagementRepository                    Application/Abstractions/IWorkManagementRepository.cs
      v
  InMemoryWorkManagementRepository (Singleton) Program.cs:35
      5 x Dictionary<Guid,T> + List<AuditEvent>, one object _lock   :9-15
      seeded in the constructor: 4 members, 2 projects, 5 tasks, 2 goals, 1 rule   :148-180
```

Everything above the repository line survives a swap to a real database. Everything below it is a demo.

## 1. Make it multi-tenant

Today there is no tenant at all. `CurrentUser` is `(Guid Id, WorkspaceRole Role)` (`backend/src/BuildAsana.Application/Security/CurrentUser.cs:5`), built from two headers (`backend/src/BuildAsana.Api/HttpExtensions.cs:11-19`), and every list method returns everything in the dictionary: `ListProjectsAsync` has no filter at all (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:17-21`), and `ListTasksAsync` filters only by optional `projectId` (`:42-46`).

The change is a `WorkspaceId` on `CurrentUser` and on every entity, then a filter that cannot be forgotten. In EF Core that is a global query filter (`modelBuilder.Entity<WorkTask>().HasQueryFilter(t => t.WorkspaceId == tenant.Id)`), not a `.Where` in each of the six list methods, because the seventh one written next quarter is the leak. Trade-off: a global filter is invisible at the call site, so anyone using `IgnoreQueryFilters()` for an admin report must justify it in review. The cheaper alternative, passing a tenant id through every repository signature, is explicit but relies on discipline forever, and `IWorkManagementRepository` already has 14 methods (`backend/src/BuildAsana.Application/Abstractions/IWorkManagementRepository.cs:7-25`) that would all grow a parameter.

## 2. Two people move the same task at once

`UpdateTaskStatusAsync` reads the task at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:93`, mutates it at `:99` and saves at `:100`. The repository's `lock` (`backend/src/BuildAsana.Infrastructure/InMemoryWorkManagementRepository.cs:9`) makes each of those three calls atomic and the sequence not atomic, and `GetTaskAsync` hands back the stored object reference (`:77`), so a second caller is mutating the same instance the first is about to save. Last write wins, silently.

The fix is a concurrency token: `RowVersion` on `WorkTask`, so EF Core emits `UPDATE ... WHERE Id = @id AND RowVersion = @original`, and a zero-row result raises `DbUpdateConcurrencyException`, which the API maps to 409 with the current server state. Trade-off: the client now has to handle 409, and `BoardView`'s optimistic dropdown (`frontend/src/features/tasks/BoardView.tsx:53`) has to refetch rather than just roll back as it does at `frontend/src/App.tsx:62`. That is more work than a database-level lock, and it is the right kind of work, because pessimistic locks held across a user round trip are how you deadlock a board.

## 3. Automations as background jobs

`RunAutomationsAsync` runs inline, inside the request, at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:76`, `:102` and `:123`. Every rule that matches mutates and saves the task before the caller gets a response. With one seeded rule that is invisible; with fifty rules per project it is the p99.

Move it to an outbox. In the same transaction that saves the task, insert a row into an `OutboxMessages` table describing the trigger, and let a background worker read, execute and mark done. Trade-off: the response no longer reflects automation effects, so `CaseInsensitiveStatusAutomation_ExecutesAndAuditsOnlyWhenRun` (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:84-102`), which asserts `moved.Value!.Status` is already `Done` in the PATCH response, becomes wrong by design, and the UI needs polling or a push. You also inherit at-least-once delivery, which is precisely where the `executed` flag at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:253` earns its keep: the audit event must stay tied to the branch actually running, or retries inflate the trail.

## 4. Pagination at a million tasks

`ListTasksAsync` materializes every matching task, sorts it in memory with `OrderBy(task => task.Status).ThenBy(task => task.DueDate)` and maps it all (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:42-46`), and `loadWorkspaceData` asks for all seven collections at once with `Promise.all` (`frontend/src/lib/api.ts:8-16`). At a million rows that is a sorted full table scan per page load.

Keyset pagination, not `OFFSET`. Sort by a stable composite, for example `(Status, DueDate, Id)`, take 50, and return the last row's key as a cursor, because `OFFSET 900000` still walks 900,000 rows. That forces an index on the same composite and a tenant-scoped prefix. Trade-off: no "jump to page 4000", and the sort key stops being a presentation detail. Note the ordering is currently by enum ordinal (`backend/src/BuildAsana.Domain/Work/Enums.cs:11-19`), which is fine as a stable key but is not a business ordering anyone chose.

## 5. Real authentication

`backend/src/BuildAsana.Api/HttpExtensions.cs:16` defaults an unparseable `X-Role` to `WorkspaceRole.Admin`. Anyone can send `X-Role: Admin`, and sending nothing also gets Admin. That is the single most dangerous line in the repository for anything beyond a demo.

Replace it with JWT bearer authentication and build `CurrentUser` from validated claims, keeping `AccessPolicy` exactly as it is (`backend/src/BuildAsana.Application/Security/AccessPolicy.cs:7-11`). That separation is already right: `AccessPolicy` is pure and takes a `CurrentUser`, so it does not know where identity came from and does not need to change. Trade-off: role in the token goes stale when a member is demoted, so either short token lifetimes or a per-request membership lookup, and a lookup puts a database call in front of every authorization decision. The default must also invert: no valid principal means 401, not Admin.

## 6. Observability

Today there is `app.MapHealthChecks("/health")` (`backend/src/BuildAsana.Api/Program.cs:43`), asserted by `Health_IsReachable` (`backend/tests/BuildAsana.Application.Tests/WorkApiEndpointTests.cs:63-71`), `app.UseExceptionHandler()` (`backend/src/BuildAsana.Api/Program.cs:39`), and no logging, metrics or tracing anywhere in the service.

The audit log is the head start: `AuditEvent` already records actor, action, entity type, entity id and metadata (`backend/src/BuildAsana.Domain/Work/AuditEvent.cs:16-20`). Add structured logging with the same action strings plus a correlation id, OpenTelemetry traces around the service methods, and a counter per `Result` failure message. The counter that matters here is failures by reason: a spike in "Task status is invalid." means a client is sending numeric enums, which is exactly the 400 that `backend/tests/BuildAsana.Application.Tests/WorkApiEndpointTests.cs:23-41` pins. Trade-off: audit and telemetry have different retention and privacy rules, so they must stay separate stores even though they start from the same call site at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:242-243`.

## 7. Migrating persistence

The repository interface is the seam, and it is already clean: 14 async methods over domain types with no leaked `IQueryable` (`backend/src/BuildAsana.Application/Abstractions/IWorkManagementRepository.cs:7-25`). Swapping the singleton registration at `backend/src/BuildAsana.Api/Program.cs:35` for an EF Core implementation is a one-line composition change.

What does not survive the swap is the behavior the dictionary provides free. `GetTaskAsync` returns a live reference, so a mutation without `SaveTaskAsync` still persists; with EF Core change tracking that is still true, and worse, because `SaveChangesAsync` writes every tracked mutation including ones nobody intended, which is why the candidate-first rule in `WorkTask.Plan` (`backend/src/BuildAsana.Domain/Work/WorkTask.cs:47-53`) matters more after the migration, not less. The existence checks at `backend/src/BuildAsana.Application/Work/WorkManagementService.cs:62-70` and `:141-144` become foreign keys that enforce the rule under concurrency, with the explicit check kept only for the readable message. And the two independent writes in `CreateGoalAsync` (`:147-148`) collapse into one `SaveChangesAsync`, which is the first real transaction this codebase would ever have. Trade-off: the test suite gets slower and needs a real database or a per-test container, and the current pattern of newing up the repository directly (`backend/tests/BuildAsana.Application.Tests/WorkManagementServiceTests.cs:162-163`) stops working.

## 8. What would you not change?

The layering. Domain throws for programming errors, application returns `Result<T>` for expected client failures (`backend/src/BuildAsana.Domain/Common/Result.cs:3-8`), and exactly one line decides the HTTP shape (`backend/src/BuildAsana.Api/HttpExtensions.cs:21-24`). The one change I would make there is giving `Result<T>` a failure kind, because today "Task was not found." (`backend/src/BuildAsana.Application/Work/WorkManagementService.cs:96`) is a 400 when it should be a 404, and no amount of scaling fixes a status code.
