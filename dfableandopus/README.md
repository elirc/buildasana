# BuildAsana interview pack

Job-readiness material for the BuildAsana work-management app. The sibling folder `astraupskill/` teaches how the code works; this folder turns the same code into answers you can give a hiring panel.

## What this project is, in one paragraph

BuildAsana is a .NET 8 layered ASP.NET Core minimal-API backend (Domain, Application, Infrastructure, Api under `backend/BuildAsana.sln`) with a React 18 / Vite / TypeScript read-and-local-update shell in `frontend/`. It models projects, work tasks, goals, automation rules and an audit log over an in-memory repository. The work I can talk about is a bounded repair: `WorkTask.Plan` assigned scalar fields before enumerating tags, so a tag sequence that threw halfway left priority, due date and estimate changed on a failed call; `CreateGoalAsync` saved a goal without checking that the owner existed; and `RunAutomationsAsync` wrote an `automation.executed` audit event after every matching rule, including rules whose action had no execution branch. The repair made `Plan` candidate-first, added the owner lookup, gated the audit behind an `executed` flag, and added HTTP-level tests that boot the real API in-process with `WebApplicationFactory<Program>`. The frontend write path was changed from swallowing failures into `null` to a discriminated `StatusChangeResult` with an optimistic-update rollback and a `role="alert"` banner.

## Target stacks

C#/.NET backend roles first (minimal APIs, layered architecture, xUnit, EF Core as the "what would this become" question). The React/TypeScript material in files 01, 03 and 05 covers full-stack CRUD roles.

## Two-week use

- Days 1-3: read `01-INTERVIEW-QUESTIONS.md` with the source open; answer out loud before reading the model answer.
- Days 4-5: write your own version of the three stories in `02-STORIES-AND-RESUME.md` and time the 60-second summary.
- Days 6-8: run `03-CODE-READING-DRILL.md` cold, one drill per sitting, no scrolling to the `<details>`.
- Days 9-11: do `04-TAKE-HOME.md` under a real 3-4 hour clock and grade yourself with its rubric.
- Days 12-13: `05-SYSTEM-DESIGN-FOLLOWUPS.md` out loud at a whiteboard.
- Daily: `06-FLASHCARDS.md`.

## Files

1. [Interview questions](01-INTERVIEW-QUESTIONS.md)
2. [Stories and resume](02-STORIES-AND-RESUME.md)
3. [Code reading drill](03-CODE-READING-DRILL.md)
4. [Take-home](04-TAKE-HOME.md)
5. [System design follow-ups](05-SYSTEM-DESIGN-FOLLOWUPS.md)
6. [Flashcards](06-FLASHCARDS.md)

Honesty rule carried over from `astraupskill/VERIFICATION.md`: persistence is a dictionary, `X-Role` is not authentication, and there is no frontend test runner. Say so in the room before the interviewer finds it.
