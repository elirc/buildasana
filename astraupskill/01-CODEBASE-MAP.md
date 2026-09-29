# 1. Codebase map

The solution begins at `backend/BuildAsana.sln`, with Domain, Application, Infrastructure, Api, and xUnit test projects. Domain owns entities and enums. Application owns request records, mapping, access policy, and `WorkManagementService`. Infrastructure owns `InMemoryWorkManagementRepository`, which seeds members, projects, tasks, goals, and one approval automation. Api wires dependency injection and minimal routes. The frontend is a React/Vite read-and-local-update shell.

`WorkTask` stores status, priority, due date, estimate, tags, dependencies, and comments. `Plan` changes several values at once; this is the high-risk mutation seam because a failed tag enumeration can occur after scalar assignment. `ChangeStatus` is a smaller mutation seam. `AutomationRule` stores trigger/action/value and enabled state. `Goal` stores an owner reference and progress. `Result<T>` represents an expected client failure without throwing.

The service checks `IAccessPolicy` before mutations. Project and task creation already check referenced owners, projects, and assignees. The repair adds the analogous goal owner check and automation project check. It validates enum values with `Enum.IsDefined`, checks that a `MoveToStatus` value parses to a defined `TaskStatus`, and rejects actions that the execution loop does not implement.

`RunAutomationsAsync` lists rules for a task project and filters enabled rules by trigger. The supported branches are `CreateApproval` and `MoveToStatus`; the latter accepts case-insensitive names. The loop now sets an `executed` flag and appends `automation.executed` only after a supported branch runs and saves the task. A skipped unsupported or invalid rule does not create misleading audit history.

`Program.cs` maps minimal API endpoints under `/api/work`. JSON strings are converted to enums with `JsonStringEnumConverter`; actor identity is a demo header parsed by `HttpExtensions.ToCurrentUser`. `Result<T>.ToHttpResult` returns 200 for success and a 400 Problem Details response for expected service failures. The added HTTP test starts the API on loopback, gets a seeded task, sends numeric status 999, asserts 400, and always kills the child process.

The frontend calls GET endpoints in parallel and falls back to `mockData` when the API is unavailable. It sends `X-Role: Admin` as a demo header. Its build repairs are independent of backend policy: the JSX arrow is escaped, Lucide icon types use `LucideIcon`, Vite config uses bundler resolution, and `vite-env.d.ts` supplies `import.meta.env` types.

