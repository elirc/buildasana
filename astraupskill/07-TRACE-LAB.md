# 7. Trace lab

First GET /api/work/tasks and copy the id of a returned task. Replace the placeholder below with that real GUID before sending this request; the literal placeholder does not match the GUID route:

```http
PATCH /api/work/tasks/<actual-task-guid>/status
X-Role: Admin
Content-Type: application/json

{"status":999}
```

Minimal API matches the GUID route and binds `UpdateTaskStatusRequest`. `JsonStringEnumConverter` is configured for enum serialization; numeric JSON can still produce an enum cast value. `HttpExtensions.ToCurrentUser` maps the demo header to an Admin `CurrentUser`. The service first calls `RequireTaskWrite`, then `Enum.IsDefined(request.Status)`. Because 999 is not declared, it returns `Result<WorkTaskDto>.Failure("Task status is invalid.")`. No task lookup, save, audit, or automation occurs. `ToHttpResult` maps that result to a 400 Problem Details response.

Trace the valid request `{"status":"InProgress"}`. Use the declared enum spelling at the HTTP boundary. The separate automation action value also accepts the lowercase name done, as the service regression test demonstrates. The service loads the task, calls the domain guard, saves, audits `task.status_changed`, then runs matching rules. If a matching MoveToStatus rule says `done`, the action runs, saves, and audits `automation.executed`. If a rule has an unsupported action, the switch has no branch and the executed flag remains false.

Trace a task creation with one late-invalid tag. Access succeeds, request-level validation sees a blank/null tag if applicable, and returns a client failure before references. For direct domain use, `Plan` materializes the enumerable before assigning. Either route avoids a partially planned task. Trace a missing goal owner similarly: access succeeds, member lookup fails, and the repository's goal dictionary and audit list remain unchanged.

Review checklist:

- Are all enum casts followed by `Enum.IsDefined`?
- Does a domain method materialize fallible collections before assignment?
- Are references checked before constructing and saving entities?
- Are unsupported automation actions rejected or skipped without executed audit?
- Does the valid case-insensitive status action produce both state and audit evidence?
- Does permission run before mutation?
- Does HTTP invalid input become a deliberate 400 rather than a 500?
- Are demo identity headers documented as limitations?
- Are frontend compile repairs expressed by types/config rather than `any`?

The in-memory repository's shared object references make successful saves easy to observe, but they are not durable transaction semantics. A production repository would need database constraints and transaction tests around these same preconditions.

Compare the trace with the create path. A task create checks workspace permission, validates priority/estimate/tags, checks project and assignee references, constructs the task, plans it, saves it, audits creation, and then runs automations. A goal create checks permission, checks the owner, constructs, saves, and audits. An automation create checks permission, input enums/action support, project existence, constructs, saves, and audits creation. The same shape repeats: decide, validate, mutate, record. When a new endpoint breaks that sequence, write a trace before writing a fix.
