# BuildAsana

BuildAsana is an Asana-inspired work management system built for learning production-quality C#, .NET, and React patterns. It is intentionally scoped as a serious scaffold rather than a tiny clone: it models projects, tasks, capacity, goals, automations, approvals, RBAC, audit events, and executive portfolio health.

## Stack

- Backend: ASP.NET Core 8 minimal API, clean architecture, domain entities, application services, repository abstraction, in-memory infrastructure adapter.
- Frontend: React 18, TypeScript, Vite, typed API client, resilient mock fallback, responsive enterprise workspace UI.
- Tests: xUnit application-service tests.

## Features Modeled

- Project and task tracking with status, priority, due dates, estimates, tags, dependencies, comments, and approval requirements.
- Enterprise controls: role-aware writes, audit trail, explicit access policy, automation execution hooks.
- Portfolio dashboards: completion rate, blocked work, at-risk work, project health, workload/capacity utilization.
- Goals/OKRs with progress tracking.
- Automation rules for trigger/action workflows.
- Frontend fallback data so you can study and iterate on UI patterns without running the API.

## Run It

The workspace currently does not have `dotnet` available on PATH, so I could not compile the backend here. Once the .NET 8 SDK is available:

```powershell
cd backend
dotnet restore
dotnet test
dotnet run --project src/BuildAsana.Api
```

In another terminal:

```powershell
cd frontend
npm install
npm run dev
```

Frontend: `http://127.0.0.1:5173`

Backend: `http://localhost:5088`

Health check: `http://localhost:5088/health`

## API Examples

```http
GET /api/work/dashboard
GET /api/work/tasks
PATCH /api/work/tasks/{taskId}/status
X-Role: Admin
Content-Type: application/json

{ "status": "InReview" }
```

Role behavior is intentionally simple for learning. Send `X-Role: Viewer`, `Contributor`, `Manager`, or `Admin` to exercise the access policy.

## Architecture Notes

See [docs/architecture.md](docs/architecture.md) for the backend layering, frontend data flow, and suggested next steps for turning the in-memory learning scaffold into a persistent production service.

The focused validation and automation walkthrough is in [`astraupskill/README.md`](astraupskill/README.md), with runnable matched exercises and finite verification notes.
