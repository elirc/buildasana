# Verification

Astra reviewed the final source changes, nine learning chapters, exact original snapshots and the command records linked below. The accepted backend check is backend-test-release-05: nine xUnit tests passed, zero failed. Three tests existed before this change and six were added. (A later fix pass replaced the child-process HTTP test with three `WebApplicationFactory<Program>` tests, so the current count is 11 - see the fix-pass section at the end of this file.) The Release solution build passed with zero warnings and errors. The frontend build includes TypeScript compilation followed by Vite; that command and ESLint both passed. No browser session was exercised.

## Repeat from this project folder

Use PowerShell from the delivered project root. Install the .NET SDK needed to build the net8.0 projects and Node/npm for the frontend. On this review machine, SDK 10.0.302 and runtime 10.0.10 were installed, with no .NET 8 runtime. The recorded checks explicitly set DOTNET_ROLL_FORWARD=Major. On a machine with the native .NET 8 runtime you can omit that override; native .NET 8 execution was not covered here.

    $env:DOTNET_ROLL_FORWARD = 'Major'
    dotnet restore backend/BuildAsana.sln
    dotnet build backend/BuildAsana.sln --configuration Release --no-restore
    dotnet test backend/BuildAsana.sln --configuration Release --no-build --logger trx
    Push-Location frontend
    npm.cmd ci --no-audit --no-fund
    npm.cmd run build
    npm.cmd run lint
    Pop-Location

Run each line after the preceding command succeeds. The HTTP tests no longer start an external server: they boot the API in-process with `WebApplicationFactory<Program>`, so no port needs to be free, there is no readiness loop and there is no child process to terminate. (The delivered version spawned `dotnet run` on port 51937 and polled `/health` up to 40 times; chapter 04 compares the two.) These are still not end-to-end browser tests.

## Evidence and interpretation

[Backend build](evidence/backend-build-release-06.log), [backend test output](evidence/backend-test-release-05.log), [xUnit result](evidence/buildasana-release-05.trx), [frontend build](evidence/frontend-build-01.log), [frontend lint](evidence/frontend-lint-01.log) and [result summary](evidence/results.json) are project-local copies. Their adjacent JSON records retain the exact historical commands, environment overrides and timestamps. Historical staging paths describe where those checks ran; the repeat commands above work from this project folder without the orchestration workspace.

Earlier HTTP attempts failed due to process startup/build configuration, eager output waiting and an overly short client timeout. The final passing record supersedes them. One interrupted wrapper retained a running status even after its process ended; it is not counted as evidence of success. No executable source changed during the final documentation review. Generated frontend Vite JavaScript/declarations and TypeScript build-info files are omitted from delivery; the checked-in TypeScript configuration regenerates them during the build.

The repository is in-memory and returns shared domain objects. Its locks are not a multi-operation database transaction. These checks do not establish rollback of service sequences, parallel request safety, persistence after restart or PostgreSQL behavior. Demo X-Actor-Id/X-Role headers are not authentication. Frontend API failure still falls back to demo data, and board edits remain local UI state. Unsupported automation branches are rejected on creation, but the suite does not directly inject a legacy unsupported rule to test its skipped audit. Audit-after-save failures and other existing constructor validation paths remain separate extension work. No real account, payment provider, webhook or external service was used.

## Fix-pass re-run (2026-09-17)

The child-process HTTP test was replaced with `WebApplicationFactory<Program>` (see chapter 04), and the frontend write-side mock fallback was replaced with a rollback plus a `role="alert"` banner (see chapter 02).

- `backend/tests/BuildAsana.Application.Tests/BuildAsana.Application.Tests.csproj` now references `Microsoft.AspNetCore.Mvc.Testing` 10.0.10 and the API project, and targets `net10.0` while the application projects stay on `net8.0`. Reason, recorded honestly: running a `net8.0` test host under `DOTNET_ROLL_FORWARD=Major` on this machine pairs a .NET 10 `System.Text.Json` with the 8.0 `TestHost` and fails with `The PipeWriter 'ResponseBodyPipeWriter' does not implement PipeWriter.UnflushedBytes`. Targeting `net10.0` makes `dotnet test` work with no roll-forward override. On a machine with the .NET 8 runtime installed, `net8.0` + `Microsoft.AspNetCore.Mvc.Testing` 8.0.8 is equivalent.

```
dotnet test backend/tests/BuildAsana.Application.Tests/BuildAsana.Application.Tests.csproj -c Release
Passed!  - Failed:     0, Passed:    11, Skipped:     0, Total:    11, Duration: 11 s - BuildAsana.Application.Tests.dll (net10.0)
```

That is 8 service/domain cases plus 3 HTTP cases (invalid status → 400, rejected patch leaves the task and the task count unchanged, `/health` reachable). The delivered count was 9 (8 + one child-process HTTP test).

- Frontend: `npx tsc --noEmit -p tsconfig.json` in `frontend/` exited 0 against a `node_modules` copied in for the check and removed afterwards. There is still **no** frontend test; the rollback behaviour is source-reviewed only.
- `astraupskill/evidence/results.json`: the mangled limit string ("port51937", "its40 readiness attempts") had its missing spaces restored and now marks that limit as superseded by the in-process HTTP tests. Only the spacing and that note changed; no recorded number was altered. The copy of the same record under `astra-remaining-improvements/deliveries/e09d7ae4ffff.json` is Astra's own evidence folder and was left untouched, so it still shows the original mangled text.
