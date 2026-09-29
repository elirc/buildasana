# 5. Practice

Use the real namespaces and test project. Every exercise has a matching solution in chapter 6. Create a fresh `InMemoryWorkManagementRepository` for service exercises so counts are independent.

## Exercise 1: numeric status

Construct a `WorkTask`, call `ChangeStatus((TaskStatus)999)`, assert `ArgumentOutOfRangeException`, and assert the original status is still `Backlog`.

## Exercise 2: late tag failure

Plan a task with priority High, a date, estimate 4, and tags `alpha`/`beta`. Give `Plan` an iterator that yields `new-tag` then throws. Assert priority, date, estimate, status, and tags all retain their snapshots.

## Exercise 3: invalid automation request

Call `CreateAutomationRuleAsync` with an existing project, `AutomationAction.MoveToStatus`, and action value `999`. Assert failure, unchanged rule count, and unchanged audit count.

## Exercise 4: unsupported action

Call the same service with defined `AutomationAction.SendWebhook`. Assert the deliberate “not supported yet” failure and no saved rule. Explain why a defined enum value is still not necessarily an implemented feature.

## Exercise 5: valid case-insensitive move

Create a `MoveToStatus` rule with action value `done`, trigger `StatusChanged`, update a seeded task to `InProgress`, and assert the final DTO status is `Done`. Search audit events for `automation.executed` with the created rule id.

## Exercise 6: goal owner integrity

Call `CreateGoalAsync` with a random owner id. Assert failure and unchanged goal/audit counts. Then repeat with a member id and assert success.

## Exercise 7: denied mutation

Use `WorkspaceRole.Viewer` to create a valid task. Assert failure and unchanged task/audit counts. The count assertions prove no task or audit was persisted. Read the service to confirm permission precedes reference lookups; proving lookup ordering dynamically would require an instrumented repository.

## Exercise 8: HTTP boundary

Run the existing `WorkApiEndpointTests.InvalidStatus_IsAClientFailure` test. Identify where JSON binding, `UpdateTaskStatusAsync`, `Result<T>`, and `ToHttpResult` each contribute to the 400 response. State why this test is stronger than directly calling the service alone.

Then write a fourth endpoint test yourself, in the same class, using the injected `WebApplicationFactory<Program>` fixture: `POST /api/work/goals` with an `ownerId` that is a random `Guid` must return 400, and a follow-up `GET /api/work/goals` must show the same number of goals as before. Predict both the status code and the count before you run it.

## Exercise 8b: swap a dependency in the factory

`WebApplicationFactory` can replace registered services. Using `_factory.WithWebHostBuilder(builder => builder.ConfigureServices(services => { ... }))`, replace `IWorkManagementService` (or the repository) with a stub that throws on `UpdateTaskStatusAsync`, and assert the endpoint returns 500 rather than a fabricated 200. Write down why this is a *different* test from the 400 case, and which of the two a `Result<T>` is for.

## Exercise 8c: a rejected write must not stay on screen

Read `handleStatusChange` in `frontend/src/App.tsx` and `changeTaskStatus` in `frontend/src/lib/api.ts`. Write down, as a sequence, what the user sees when the server answers 400 to a status change: what appears immediately, what is rolled back, and what is rendered afterwards. Then state what the *previous* version of this code did instead, and why "the request failed silently and the new status stayed on screen" is worse than an error message.

## Exercise 9: frontend contract review

Read `frontend/src/App.tsx`, `tsconfig.json`, `src/vite-env.d.ts`, and `src/lib/api.ts`. Explain why `LucideIcon`, bundler module resolution, and Vite client declarations are compile contracts. Identify the intentional demo limitation in the `X-Role` header.

## Lab: red-first from the snapshots

`snapshots/` holds the exact pre-change files (`WorkTask-before.cs.txt`, `AutomationRule-before.cs.txt`, `WorkManagementService-before.cs.txt`). Use them to watch the suite fail before you trust it:

1. Copy each snapshot over its real file (`backend/src/BuildAsana.Domain/Work/WorkTask.cs`, `.../Work/AutomationRule.cs`, `backend/src/BuildAsana.Application/Work/WorkManagementService.cs`).
2. **Predict, in writing, which test names go red** and what each failure message will be. Be specific: for the automation audit bug, name the assertion that catches it.
3. Run:

   ```powershell
   dotnet test backend/tests/BuildAsana.Application.Tests/BuildAsana.Application.Tests.csproj -c Release
   ```

4. Record the exact failing names and messages and compare them with your prediction. Note which tests stayed green — the happy paths usually do, which is the whole point: the delivered bugs only showed on rejected input.
5. Restore the delivered files, re-run to green, and write one sentence per failure naming the line of the repair that fixed it.
