# Architecture

## Backend

The backend follows a clean architecture shape:

- `BuildAsana.Domain`: enterprise work-management concepts and business rules. Entities know how to protect their own invariants, such as invalid task estimates or self-dependencies.
- `BuildAsana.Application`: use cases, DTO contracts, access policy, dashboard aggregation, automation execution, and audit logging.
- `BuildAsana.Infrastructure`: current repository adapter. It is in-memory by design so the learning path stays clear, but the application layer only depends on `IWorkManagementRepository`.
- `BuildAsana.Api`: HTTP boundary. It extracts a demo user from headers, maps failures to problem responses, and groups work endpoints under `/api/work`.

This keeps business behavior away from ASP.NET details and makes persistence replaceable.

## Frontend

The frontend is organized by feature:

- `src/lib`: shared types, API client, mock seed data, and local optimistic state helpers.
- `src/features/dashboard`: portfolio and capacity views.
- `src/features/tasks`: operational board and task movement.
- `src/App.tsx`: shell, navigation, view composition, and top-level data orchestration.

The API client tries the .NET API first. If it is unavailable, it falls back to mock data with the same shape. That lets you learn React composition immediately, then study the backend integration separately.

## Production Upgrade Path

Good next steps:

- Replace `InMemoryWorkManagementRepository` with EF Core and PostgreSQL.
- Add real authentication using OpenID Connect, tenant-aware authorization, and signed audit identity.
- Add command validation with a validation pipeline.
- Introduce optimistic concurrency for task updates.
- Add domain events for automation execution and notifications.
- Add pagination, filtering, and saved views for larger workspaces.
- Add frontend tests for board interactions and API failure states.
- Add CI that runs `dotnet test`, `npm run build`, and linting on every pull request.
