# 2. Concepts

An enum is a finite set only when the runtime verifies membership. In .NET, `(TaskStatus)999` is legal as a cast and `Enum.TryParse<TaskStatus>("999", out var status)` can return true. Neither result proves the value is one of the declared names. `Enum.IsDefined(status)` closes that gap. The same rule applies to `WorkspaceRole`, `AutomationTrigger`, `AutomationAction`, and `TaskPriority` when data comes from JSON or an untyped caller.

Candidate-first mutation means all fallible work completes before the entity is changed. `WorkTask.Plan` now validates priority and estimate, materializes normalized tags, and only then assigns priority, date, estimate, and the tag list. If enumeration throws or a tag is null/blank, old fields remain intact. The service repeats request-level checks so expected bad input becomes `Result.Failure`, which the API maps to 400. Domain checks remain useful for callers that bypass the service.

Reference integrity is a business precondition. A project owner, task project, task assignee, and goal owner must exist in the current repository before saving the new entity. The goal defect was an omission: `CreateGoalAsync` constructed and saved a goal without looking up `OwnerId`. The analogous member lookup now occurs before construction and audit. The in-memory repository is a dictionary, so these tests prove call ordering and counts; they do not prove a database foreign key.

Automation audit accuracy is a truthfulness property. A rule being selected is not the same as an action being executed. A rule with `SendWebhook` cannot be called executed when the loop has no webhook branch. The service therefore supports only the two implemented actions for new rules and audits only when `CreateApproval` or a defined `MoveToStatus` actually runs. The existing seeded approval behavior remains valid. No external webhook is invented.

The minimal API boundary serializes enum strings and invokes service methods. A malformed or numeric value may bind to an enum value, so service validation remains necessary. `ToHttpResult` provides a deliberate 400 for `Result.Failure`; unexpected exceptions still belong to ASP.NET exception handling. The test starts the real API on `127.0.0.1`, so it crosses JSON binding, route selection, service validation, and response serialization.

The frontend type system is also a runtime-adjacent boundary. `LucideIcon` accepts the library's `size` union, while `ComponentType<{ size?: number }>` was too narrow. Vite's client declarations define `ImportMeta.env`; bundler resolution lets TypeScript resolve Vite's Rollup subpath. These repairs affect compilation and do not claim new frontend product behavior.

The order of checks is part of the behavior. Permission belongs before mutation, enum/request validation belongs before reference or persistence work, and reference checks belong before constructing an entity whose constructor may throw. Audit belongs after a successful state change. Reordering these checks can preserve a happy-path response while changing side effects on a failure path. That is why the tests compare independent collections and inspect the saved task, rather than checking only the returned error text.


## When a fallback is honest, and when it is a lie

This repository contains both kinds of fallback, and the difference is the rule to carry into every job:

> **A read-only view may degrade to labelled sample data. A write must never synthesize success.**

`loadWorkspaceData` in `frontend/src/lib/api.ts` catches a failed fetch and returns `createMockWorkspaceData()` with `source: "mock"`, and `App.tsx` renders that as a visible "Mock data" badge in the header. That is acceptable: nothing has been claimed to have happened, the user can see the data is not real, and a demo shell still renders when no backend is running.

`changeTaskStatus` is the other case. It used to catch every failure and return `null`, while `handleStatusChange` had already applied an optimistic `applyLocalStatusChange` — so a 400 from the server (say, `status: 999` rejected by `WorkTask.ChangeStatus`) or a dropped connection left the new status on screen with no error anywhere. The UI was claiming a save that never happened. It now returns a discriminated result:

```ts
export type StatusChangeResult =
  | { ok: true; task: WorkTask }
  | { ok: false; error: string };
```

and `handleStatusChange` keeps the previous workspace, rolls back to it when `ok` is false, and renders the message in a `role="alert"` banner. Optimistic updates are fine — they are how a responsive UI feels fast — but an optimistic update is a *promise you must keep or retract*.

The `.netvg` course in this collection is the same lesson with a worse symptom: there, a quote form caught every failed `fetch` and computed a plausible monthly cost from mock data, so a legitimate business rejection ("contractor management is not available in Japan") showed the customer a real-looking price. Read the two together. The test that catches this class of bug is never "did the request get sent" — it is "after a rejected write, is the visible state still the old state, and is there an error the user can read?".


## What the dictionary cannot do: from `ConcurrentDictionary` to `SaveChangesAsync`

`InMemoryWorkManagementRepository` is a dictionary behind a `lock`. It is honest about being a demo, but it hides the single most important property of a real CRUD backend: **a unit of work**. Look at `CreateGoalAsync`: it saves the goal and then writes an audit event. Those are two independent stores today. If the audit write threw, the goal would already be saved and nothing would take it back — the exact "an audit log that lies" failure this course is about, arriving from the other direction.

With EF Core the two writes become one atomic change:

```csharp
public async Task<Result<GoalDto>> CreateGoalAsync(CurrentUser user, CreateGoalRequest request, CancellationToken ct)
{
    // ... policy + validation + lookups first, exactly as now ...
    var goal = Goal.Create(request.Title, owner.Id, request.TargetValue);

    db.Goals.Add(goal);
    db.AuditEvents.Add(AuditEvent.For(user.Id, "goal.created", goal.Id));

    // One SaveChangesAsync = one transaction = both rows or neither.
    await db.SaveChangesAsync(ct);
    return Result<GoalDto>.Success(goal.ToDto());
}
```

`SaveChangesAsync` wraps every tracked change in a single database transaction, so the goal row and the audit row land together or not at all. When the work spans more than one `SaveChangesAsync` — or calls something external — you open the transaction yourself:

```csharp
await using var tx = await db.Database.BeginTransactionAsync(ct);
try
{
    await db.SaveChangesAsync(ct);          // the entity
    await auditService.RecordAsync(..., ct); // its audit trail, same connection
    await tx.CommitAsync(ct);
}
catch
{
    await tx.RollbackAsync(ct);             // nothing survives a partial write
    throw;
}
```

Three more mappings worth knowing before you copy anything from this repository into one that has a database:

| In-memory here | Relational equivalent |
|---|---|
| `lock` around read-modify-write in the repository | A concurrency token: `[Timestamp] public byte[] RowVersion { get; set; }` (or `.IsConcurrencyToken()`), which makes EF emit `UPDATE ... WHERE RowVersion = @original` and raise `DbUpdateConcurrencyException` when someone else wrote first → HTTP 409. A `lock` protects one process; a token protects every process. |
| Returning shared entity references from the dictionary | EF returns tracked entities from its change tracker; use `AsNoTracking()` for reads you will not save. The candidate-first `Plan` lesson matters *more* with EF, because a mutated tracked entity gets written by the next `SaveChangesAsync` even if nobody asked. |
| "Does this id exist" checks followed by an insert | A foreign key. The database rejects the orphan for you, and a `DbUpdateException` with a constraint name is the failure you map to a 400. Checking first is still useful for a readable message, but the constraint is what makes the rule true under concurrency. |
| Seeded lists in the constructor | A seeder or `HasData` in a migration, run once, with the same data checked into source control. |

Nothing in this repository implements any of that, which is exactly why every test here asserts counts and field values rather than claiming transactional safety.
