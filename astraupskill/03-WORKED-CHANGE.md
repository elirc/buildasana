# 3. Worked change

The original files are preserved in `snapshots/AutomationRule-before.cs.txt`, `WorkTask-before.cs.txt`, and `WorkManagementService-before.cs.txt`. In the original `WorkTask.Plan`, scalar fields were assigned before `_tags.AddRange(tags.Select(...))`. An enumerable that throws on its second item could leave priority, due date, estimate, and cleared tags changed even though the operation failed. The repaired method computes:

```csharp
var normalizedTags = tags.Select(tag =>
        string.IsNullOrWhiteSpace(tag)
            ? throw new ArgumentException("Tags cannot contain null or blank values.", nameof(tags))
            : tag.Trim())
    .Where(tag => tag.Length > 0)
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();
```

Read your own guard clauses while you are here: the `.Where(tag => tag.Length > 0)` in that chain is now **unreachable**. The `Select` above it throws on any null, empty or whitespace-only tag, and `tag.Trim()` of a string that survived that check always has length greater than zero, so the `Where` filters nothing. It is kept because it costs nothing and documents the intent ("no empty tags reach the list"), but you should be able to say *why* a line cannot fire before you leave it in — and you should delete it the moment the `Select` stops throwing, because then it silently starts swallowing input instead of rejecting it. That is the difference between a guard that documents an invariant and a guard that hides a bug.

Only after this array exists are properties assigned and tags replaced. The test uses an iterator that yields `new-tag` and then throws. It captures every field first and asserts all remain equal after the exception. The fenced normalization code is copied from WorkTask.cs. The throwing iterator and field assertions live in WorkManagementServiceTests.cs; together they demonstrate prevalidation of this domain method, not a database transaction.

The original automation loop audited every matching rule after the switch. A rule with an unhandled action or an invalid parsed status still received `automation.executed`. The new `executed` local starts false. `CreateApproval` sets it after requiring approval and saving; `MoveToStatus` sets it only after parsing and `Enum.IsDefined`; the audit call is inside `if (executed)`. Creation validates supported actions so new invalid rules cannot enter the repository, while the execution guard keeps seeded or legacy invalid state honest.

The service now validates in this order: access policy, request enum/collection checks, referenced project/member lookup, entity construction, plan, save, audit, automation. A viewer therefore fails before task lookup or save. A missing goal owner fails before goal construction and audit. An automation with a missing project, numeric action, numeric trigger, unsupported action, or `MoveToStatus` value `999` fails with a `Result` error and unchanged counts. `CreateApproval` remains a positive case through the existing comment test; case-insensitive `done` is a positive MoveToStatus case.

The API test demonstrates the wire contract with a real process. It sends `{ "status": 999 }` to the seeded task status route with no external service. JSON binding produces a `TaskStatus` value, the service rejects it as a client failure, and the endpoint responds 400 Problem Details containing “Task status is invalid.” The child process is killed in `finally`, so the test leaves no listener.

The frontend changes are similarly bounded. `-&gt;` is valid JSX text, `LucideIcon` matches imported icons, `vite-env.d.ts` types `import.meta.env`, and both tsconfig files use bundler resolution. The app remains the existing dashboard and mock fallback; no unimplemented CRUD screen was added.

The design deliberately has validation at two levels. Application validation gives API callers a stable error string and prevents reference lookups or writes for clearly invalid requests. Domain validation protects the entity if another application service, seed routine, or future message consumer calls it directly. The two checks may look repetitive, but they serve different contracts. Removing the service check would turn a user error into an exception in some paths; removing the domain check would let a trusted internal caller create an invalid object.

The audit behavior also has two layers of evidence. A successful rule creation records `automation.created`, while a later task event can record `automation.executed` only after the branch performs work. A skipped rule can still be listed, which is useful for reviewing legacy data, but it must not be presented as having run. This is why the tests inspect both the final task and the event action/rule id rather than asserting only that the audit collection is nonempty.

The domain constructor now performs the same MoveToStatus check for direct construction. This matters because a seed or migration helper can instantiate `AutomationRule` without passing through `WorkManagementService`. A defined `AutomationAction.SendWebhook` is rejected by the service because no branch exists, while the domain still accepts enum values that are meaningful as stored data when they are supported by a future implementation. The execution loop remains defensive for legacy records and never invents an audit event.

Use the snapshots as a review exercise: in the original service, find the missing `GetMemberAsync` call in goal creation, the unguarded `Enum.TryParse`, and the unconditional audit call after the switch. In the original domain, find scalar assignment before tag enumeration and status assignment without `Enum.IsDefined`. Each location maps to one focused assertion in the new suite. This makes the change explainable to a maintainer who did not see the initial plan.
