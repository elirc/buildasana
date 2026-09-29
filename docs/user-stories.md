# User Stories And Implementation Plans

This backlog is written for learning. Each story is shaped so a junior software engineer can build it by following clear steps, while still practicing production habits: small slices, typed contracts, tests, API boundaries, and readable UI states.

## 1. Saved Task Views

**User Story**

As a team member, I want to save filtered task views so I can quickly return to the work that matters to my role.

**Why It Matters**

Enterprise teams commonly need views such as "My overdue tasks", "Blocked launch work", or "Security approval tasks". Saved views teach filtering, persistence, ownership, and reusable query models.

**Acceptance Criteria**

- A user can create a saved view with a name and filter criteria.
- Supported filters include project, status, priority, assignee, tag, due date range, and approval requirement.
- Saved views appear in the frontend navigation or board toolbar.
- Selecting a saved view filters the board without losing the underlying full task list.
- A user can rename or delete their own saved view.

**Implementation Plan**

1. Add a domain entity named `SavedTaskView` in `BuildAsana.Domain/Work`.
2. Give it fields for `Name`, `OwnerId`, and a filter object or simple properties such as `ProjectId`, `Status`, `Priority`, `AssigneeId`, `Tag`, `DueBefore`, `DueAfter`, and `RequiresApproval`.
3. Add validation in the constructor: name is required and must be under a reasonable length such as 80 characters.
4. Add DTOs and request records in `BuildAsana.Application/Work/Contracts.cs`: `SavedTaskViewDto`, `CreateSavedTaskViewRequest`, and `UpdateSavedTaskViewRequest`.
5. Extend `IWorkManagementRepository` with methods to list, get, save, and delete saved views.
6. Implement those methods in `InMemoryWorkManagementRepository` using a dictionary keyed by view ID.
7. Add methods to `IWorkManagementService`: list, create, update, and delete saved task views.
8. In `WorkManagementService`, enforce that contributors and above can create views, but only the owner or workspace managers can update/delete a view.
9. Add audit events for `saved_view.created`, `saved_view.updated`, and `saved_view.deleted`.
10. Add API endpoints under `/api/work/saved-views`.
11. In the frontend, add `SavedTaskView` types in `src/lib/types.ts`.
12. Update `loadWorkspaceData` to fetch saved views, falling back to mock saved views.
13. Add a saved-view selector to `BoardView`.
14. Implement pure filtering helpers in a new file such as `src/features/tasks/filterTasks.ts`.
15. Add a simple form for creating a saved view from the current filters.
16. Add empty states for "No saved views" and "No tasks match this view".
17. Add backend tests for permissions and saved-view filtering rules.
18. Add frontend tests later for the filtering helper if a test runner is introduced.

**Suggested Files**

- `backend/src/BuildAsana.Domain/Work/SavedTaskView.cs`
- `backend/src/BuildAsana.Application/Work/Contracts.cs`
- `backend/src/BuildAsana.Application/Work/WorkManagementService.cs`
- `backend/src/BuildAsana.Api/Program.cs`
- `frontend/src/features/tasks/filterTasks.ts`
- `frontend/src/features/tasks/BoardView.tsx`

## 2. Task Templates

**User Story**

As a project manager, I want task templates so recurring workflows can be created consistently.

**Why It Matters**

Templates are a common enterprise feature and are a good way to practice cloning structured data without copying runtime-only fields such as comments and audit history.

**Acceptance Criteria**

- Managers can create a task template with title, description, priority, estimate, tags, and default approval requirement.
- A user can create a task from a template inside a selected project.
- The created task has a new ID, new timestamps, and no comments.
- Template creation and usage are audited.

**Implementation Plan**

1. Add a `TaskTemplate` domain entity with `Name`, `Title`, `Description`, `Priority`, `EstimateHours`, `Tags`, and `RequiresApproval`.
2. Keep templates workspace-level at first instead of project-specific to reduce scope.
3. Add methods on `TaskTemplate` to update template details safely.
4. Add repository methods to list and save task templates.
5. Add request/response contracts: `TaskTemplateDto`, `CreateTaskTemplateRequest`, and `CreateTaskFromTemplateRequest`.
6. Add service methods for creating templates and instantiating a task from a template.
7. Require workspace manager permissions for creating or editing templates.
8. Allow contributors to create a task from an existing template.
9. When creating from a template, validate that the target project and assignee exist.
10. Copy only template fields into a new `WorkTask`.
11. If the template requires approval, call `RequireApproval()` on the new task.
12. Add API endpoints under `/api/work/task-templates`.
13. Seed two templates in the in-memory repository: "Security Review" and "Launch Checklist".
14. In React, add template types and mock data.
15. Add a "Create from template" button on the board toolbar.
16. Build a compact modal or inline panel with template, project, and assignee selects.
17. After creation, optimistically add the new task to local state.
18. Add tests for template permission rules and copied fields.

**Suggested Files**

- `backend/src/BuildAsana.Domain/Work/TaskTemplate.cs`
- `frontend/src/features/tasks/TaskTemplatePanel.tsx`

## 3. Recurring Tasks

**User Story**

As an operations lead, I want tasks to recur on a schedule so routine work is not recreated manually.

**Why It Matters**

Recurring tasks teach scheduling models, date calculations, background processing boundaries, and idempotency.

**Acceptance Criteria**

- A task can be marked as recurring daily, weekly, monthly, or quarterly.
- Completing a recurring task creates the next occurrence.
- The next task preserves title, description, assignee, priority, estimate, and tags.
- The next occurrence has a new due date and no comments.
- The operation is audited.

**Implementation Plan**

1. Add an enum `RecurrenceFrequency` with `Daily`, `Weekly`, `Monthly`, and `Quarterly`.
2. Add optional recurrence fields to `WorkTask`: `RecurrenceFrequency?`, `RecurrenceEndsOn`, and `ParentRecurringTaskId`.
3. Add a method `SetRecurrence(frequency, endsOn)` to `WorkTask`.
4. Add a method or domain helper to calculate the next due date.
5. Keep recurrence creation triggered by status change to `Done` for the first version.
6. In `UpdateTaskStatusAsync`, after setting status to `Done`, check if the task is recurring.
7. If recurrence is active and not past the end date, create a new `WorkTask` with copied fields.
8. Set the new task's due date using the frequency calculation.
9. Save both tasks and write an audit event.
10. Add request fields to `CreateTaskRequest` so the frontend can set recurrence on new tasks.
11. Add recurrence fields to `WorkTaskDto`.
12. Add API tests for daily, weekly, monthly, and ended recurrence behavior.
13. Add frontend badges showing recurring tasks.
14. Add recurrence controls to the task create/edit form.
15. Add an explanation in the UI when a recurring task is completed and the next one appears.
16. Watch for duplicate creation by making sure next occurrence creation happens only when transitioning into `Done`, not when repeatedly saving an already-done task.

**Suggested Files**

- `backend/src/BuildAsana.Domain/Work/Enums.cs`
- `backend/src/BuildAsana.Domain/Work/WorkTask.cs`
- `backend/src/BuildAsana.Application/Work/WorkManagementService.cs`

## 4. Task Dependencies And Blockers

**User Story**

As a contributor, I want to see dependency blockers so I know what must finish before I can start my work.

**Why It Matters**

Dependencies teach graph validation, edge cases, and UI surfacing of backend constraints.

**Acceptance Criteria**

- A task can depend on one or more other tasks.
- A task cannot depend on itself.
- A circular dependency is rejected.
- The UI displays blocked-by tasks on each task card.
- A task with incomplete dependencies is marked at risk in dashboard calculations.

**Implementation Plan**

1. Reuse the existing `DependencyIds` field in `WorkTask`.
2. Add a service method `AddTaskDependencyAsync(user, taskId, dependencyId)`.
3. Validate that both task IDs exist.
4. Validate that both tasks belong to the same workspace or project scope. For now, use same project to keep it simple.
5. Add a graph traversal helper in the application layer to detect cycles before adding a dependency.
6. Reject the request if adding the edge would create a cycle.
7. Save the task and add an audit event `task.dependency_added`.
8. Add a delete dependency method and endpoint.
9. Update dashboard `AtRiskTasks` calculation to include active tasks with incomplete dependencies.
10. Add DTO fields for dependency summaries if the frontend needs task titles, not just IDs.
11. Add API endpoints such as `POST /api/work/tasks/{taskId}/dependencies`.
12. Add frontend UI in each task card to show dependency count.
13. Add a task detail panel with a dependency list.
14. In the detail panel, add an input/select to add dependencies from the same project.
15. Disable selecting the current task.
16. Show a clear error if the backend rejects a circular dependency.
17. Add tests for self-dependency, missing dependency, and cycle detection.

**Suggested Files**

- `backend/src/BuildAsana.Application/Work/DependencyGraph.cs`
- `frontend/src/features/tasks/TaskDetailPanel.tsx`

## 5. Task Detail Drawer

**User Story**

As a user, I want a task detail drawer so I can view and edit all task information without leaving the board.

**Why It Matters**

This teaches frontend state composition, form editing, optimistic updates, and partial update API design.

**Acceptance Criteria**

- Clicking a task opens a drawer.
- The drawer shows title, description, assignee, status, priority, due date, estimate, tags, comments, dependencies, and approval status.
- Users with write permission can edit task fields.
- Changes are saved through API calls and reflected on the board.
- The drawer can be closed with a button or Escape key.

**Implementation Plan**

1. Add local state to `BoardView`: `selectedTaskId`.
2. Create `TaskDetailDrawer.tsx`.
3. Pass the selected task, members, projects, and callback handlers into the drawer.
4. Add update request records in the backend: `UpdateTaskRequest`.
5. Add `UpdateTaskAsync` to the application service.
6. In `WorkTask`, add methods to update title/description and planning fields.
7. Validate that assignee exists before changing assignee.
8. Add `PATCH /api/work/tasks/{taskId}`.
9. In the frontend API client, add `updateTask`.
10. In the drawer, use controlled inputs for editable fields.
11. Use a local draft object so typing does not immediately mutate the board.
12. Save changes on explicit Save button click.
13. Show loading, success, and error states.
14. Support Escape key by adding an effect that listens for `keydown`.
15. Add CSS so the drawer is usable on desktop and full-screen on mobile.
16. Add tests for updating fields and permission rejection.

**Suggested Files**

- `frontend/src/features/tasks/TaskDetailDrawer.tsx`
- `backend/src/BuildAsana.Domain/Work/WorkTask.cs`

## 6. Comments With Mentions

**User Story**

As a teammate, I want to mention people in comments so they are notified about relevant work.

**Why It Matters**

Mentions teach parsing, validation, notification boundaries, and auditability.

**Acceptance Criteria**

- Users can add comments containing mentions like `@maya`.
- The backend extracts mentioned members.
- Mentioned users appear in the returned comment DTO.
- A notification record is created for each mentioned user.
- Unknown mentions do not break comment creation, but are ignored or returned as warnings.

**Implementation Plan**

1. Add `CommentDto` and include comments in a task detail endpoint.
2. Add a `Notification` domain entity with `RecipientId`, `Message`, `EntityType`, `EntityId`, and `ReadAt`.
3. Add repository methods for saving and listing notifications.
4. Create a small application helper `MentionParser`.
5. Parse words starting with `@` and normalize case.
6. Match mentions against member display names or email prefixes.
7. When `AddCommentAsync` runs, create notifications for matched members.
8. Add audit event metadata with the number of mentions.
9. Add `/api/work/notifications` endpoint.
10. In the frontend, add a comments section inside the task detail drawer.
11. Add a simple textarea and submit button.
12. Show parsed mentions visually after the comment is saved.
13. Add a notification button popover in the topbar.
14. Show unread notification count.
15. Add tests for parsing, matching, duplicate mentions, and notification creation.

**Suggested Files**

- `backend/src/BuildAsana.Application/Work/MentionParser.cs`
- `backend/src/BuildAsana.Domain/Work/Notification.cs`
- `frontend/src/components/NotificationsPopover.tsx`

## 7. Approval Workflow

**User Story**

As a manager, I want approval workflows so sensitive tasks cannot be completed without review.

**Why It Matters**

Approvals model enterprise control flow and enforce business rules across status changes.

**Acceptance Criteria**

- A task can require approval.
- A manager can approve or reject the task.
- A task requiring approval cannot move to `Done` until approved.
- Approval decisions are audited.
- Rejection includes a required reason.

**Implementation Plan**

1. Add an `ApprovalDecision` entity or value object with `ApproverId`, `Approved`, `Reason`, and `DecidedAt`.
2. Add approval state to `WorkTask`: `ApprovalRequestedAt`, `ApprovedAt`, `ApprovedById`, and `RejectedReason`.
3. Add domain methods `Approve(approverId)` and `Reject(approverId, reason)`.
4. Update `ChangeStatus` or service logic so `Done` is rejected if approval is required and not approved.
5. Add service methods `ApproveTaskAsync` and `RejectTaskAsync`.
6. Require manager permissions for approval decisions.
7. Add API endpoints `POST /api/work/tasks/{taskId}/approve` and `/reject`.
8. Add response behavior for status change failures.
9. Add approval information to `WorkTaskDto`.
10. In the frontend task drawer, show approval status.
11. Show Approve and Reject buttons only for manager/admin roles in the demo.
12. Add a rejection reason input.
13. On the board, display an approval badge for tasks awaiting approval.
14. Add tests for approval-required completion, approval success, and rejection reason validation.

**Suggested Files**

- `backend/src/BuildAsana.Domain/Work/WorkTask.cs`
- `frontend/src/features/tasks/ApprovalPanel.tsx`

## 8. Time Tracking

**User Story**

As a contributor, I want to log time on tasks so my team can compare estimates with actual effort.

**Why It Matters**

Time tracking teaches child collections, aggregation, reporting, and permissions.

**Acceptance Criteria**

- Users can log date, hours, and notes against a task.
- Hours must be greater than 0 and less than or equal to 24.
- Task cards show total logged hours.
- Dashboard shows estimate variance by project.
- Time entries are audited.

**Implementation Plan**

1. Add `TimeEntry` domain entity with `TaskId`, `MemberId`, `Date`, `Hours`, and `Notes`.
2. Add validation to reject invalid hours.
3. Decide whether time entries live inside `WorkTask` or in repository storage. Prefer separate repository methods for easier reporting.
4. Add repository methods to list and save time entries.
5. Add DTOs and request records.
6. Add service methods `LogTimeAsync` and `ListTimeEntriesAsync`.
7. Require task write permission to log time.
8. Validate that the task and member exist.
9. Add total logged hours to `WorkTaskDto`.
10. Update dashboard calculations to include estimate-vs-actual by project.
11. Add endpoints under `/api/work/tasks/{taskId}/time-entries`.
12. In React, add a time log section in the task drawer.
13. Add a compact form with date, hours, and notes.
14. Update task cards to show `actual / estimate` hours.
15. Add tests for validation and dashboard aggregation.

**Suggested Files**

- `backend/src/BuildAsana.Domain/Work/TimeEntry.cs`
- `frontend/src/features/tasks/TimeTrackingPanel.tsx`

## 9. Workload Balancing Suggestions

**User Story**

As a manager, I want workload balancing suggestions so I can reduce overload before it causes delays.

**Why It Matters**

This is a good feature for practicing business logic that recommends actions without automatically changing data.

**Acceptance Criteria**

- Dashboard identifies overloaded members.
- The system suggests tasks that could be reassigned.
- Suggestions include a recommended target member and explanation.
- Suggestions do not mutate tasks automatically.
- Managers can apply a suggestion manually.

**Implementation Plan**

1. Add `WorkloadSuggestionDto` with `TaskId`, `CurrentAssigneeId`, `SuggestedAssigneeId`, `Reason`, and `EstimatedImpact`.
2. Add a method `GetWorkloadSuggestionsAsync` to the service.
3. Calculate utilization from active task estimates divided by weekly capacity.
4. Treat utilization over 0.85 as overloaded.
5. Treat utilization under 0.65 as available.
6. Select non-critical, not-blocked tasks as candidates first.
7. Avoid suggesting reassignment for tasks requiring approval in the first version.
8. Return at most five suggestions to keep the UI focused.
9. Add endpoint `/api/work/dashboard/workload-suggestions`.
10. In React, add a panel under the workload heatmap.
11. Show each suggestion with task title, from member, to member, and reason.
12. Add an "Apply" button that calls the existing or new reassign endpoint.
13. Add `ReassignTaskAsync` if it does not exist as a public use case.
14. Add audit event `task.reassigned_by_suggestion`.
15. Add tests for overloaded detection and no-suggestion scenarios.

**Suggested Files**

- `backend/src/BuildAsana.Application/Work/WorkloadSuggestionService.cs`
- `frontend/src/features/dashboard/WorkloadSuggestions.tsx`

## 10. Project Milestones

**User Story**

As a project owner, I want milestones so I can track major delivery checkpoints.

**Why It Matters**

Milestones are simpler than full timelines but still teach related entity modeling and progress calculation.

**Acceptance Criteria**

- A project can have multiple milestones.
- A milestone has name, due date, owner, status, and linked task IDs.
- Milestone progress is based on linked task completion.
- Overdue milestones appear on the dashboard.

**Implementation Plan**

1. Add `MilestoneStatus` enum: `Planned`, `AtRisk`, `Completed`.
2. Add `ProjectMilestone` domain entity.
3. Store linked task IDs in the milestone.
4. Add methods to add and remove linked tasks.
5. Add repository methods for milestones.
6. Add DTO and request records.
7. Add service methods to create, update, link task, unlink task, and list milestones.
8. Validate project, owner, and linked task IDs.
9. Calculate progress in the service by checking linked task statuses.
10. Add dashboard milestone summary.
11. Add endpoints under `/api/work/projects/{projectId}/milestones`.
12. Add a milestones panel to the project board view.
13. Show progress bars and overdue badges.
14. Add tests for progress calculation and invalid linked tasks.

**Suggested Files**

- `backend/src/BuildAsana.Domain/Work/ProjectMilestone.cs`
- `frontend/src/features/projects/MilestonesPanel.tsx`

## 11. Portfolio Timeline

**User Story**

As an executive stakeholder, I want a portfolio timeline so I can see upcoming project milestones and risk windows.

**Why It Matters**

This creates a cross-project read model and teaches timeline visualization without requiring a full calendar library.

**Acceptance Criteria**

- Timeline displays milestones and major task due dates across projects.
- Items can be filtered by project.
- Overdue or blocked items are visually distinct.
- The timeline is read-only in the first version.

**Implementation Plan**

1. Create a DTO `TimelineItemDto` with `Id`, `Title`, `ProjectId`, `ProjectName`, `Date`, `Type`, and `RiskLevel`.
2. Add service method `GetPortfolioTimelineAsync`.
3. Build timeline items from project milestones and high-priority tasks.
4. Sort by date ascending.
5. Add optional query parameter `projectId`.
6. Add endpoint `/api/work/timeline`.
7. Add frontend type `TimelineItem`.
8. Add a new nav item "Timeline".
9. Create `TimelineView.tsx`.
10. Render a vertical timeline grouped by week or month.
11. Add project filter buttons.
12. Use risk colors for overdue, blocked, and normal items.
13. Add empty state for no timeline items.
14. Add tests for sorting and filtering.

**Suggested Files**

- `frontend/src/features/timeline/TimelineView.tsx`
- `backend/src/BuildAsana.Application/Work/TimelineService.cs`

## 12. Custom Fields

**User Story**

As an admin, I want custom fields so each team can track information specific to their workflow.

**Why It Matters**

Custom fields teach metadata modeling, validation by field type, and dynamic UI rendering.

**Acceptance Criteria**

- Admins can define custom fields for tasks.
- Supported field types include text, number, date, single select, and boolean.
- Tasks can store values for defined custom fields.
- Invalid values are rejected.
- Custom fields display in the task detail drawer.

**Implementation Plan**

1. Add enum `CustomFieldType`.
2. Add `CustomFieldDefinition` entity with `Name`, `Type`, `Options`, and `IsRequired`.
3. Add `CustomFieldValue` value object or entity with `FieldDefinitionId` and `Value`.
4. Add repository methods for field definitions.
5. Add methods on `WorkTask` to set custom field values.
6. Add validation helper that checks values based on field type.
7. For single select, validate value exists in allowed options.
8. Add admin-only service methods to create/update field definitions.
9. Add task update method to set custom field values.
10. Add DTOs that include definitions and task values.
11. Add endpoints under `/api/work/custom-fields`.
12. Add frontend dynamic field renderer.
13. In the task drawer, render input type based on field type.
14. Show validation errors next to the relevant field.
15. Add tests for each field type.

**Suggested Files**

- `backend/src/BuildAsana.Domain/Work/CustomFieldDefinition.cs`
- `backend/src/BuildAsana.Application/Work/CustomFieldValidator.cs`
- `frontend/src/features/tasks/CustomFieldsEditor.tsx`

## 13. Advanced Search

**User Story**

As a user, I want advanced search so I can find tasks, projects, goals, and comments from one place.

**Why It Matters**

Search teaches read models, query objects, ranking, and frontend search states.

**Acceptance Criteria**

- Search supports a free-text query.
- Results include tasks, projects, goals, and comments.
- Results show type, title, snippet, and matching metadata.
- Empty query returns no results.
- Search results link to the relevant view or detail drawer.

**Implementation Plan**

1. Add `SearchResultDto` with `Id`, `Type`, `Title`, `Snippet`, and `RouteHint`.
2. Add service method `SearchAsync(query)`.
3. Normalize query by trimming and lowercasing.
4. Search task title, description, tags, project name, goal title, and comment body.
5. Keep ranking simple: title matches first, then tag/name matches, then body matches.
6. Limit results to 20.
7. Add endpoint `/api/work/search?query=...`.
8. In React, replace the topbar search input with controlled state.
9. Add debounce of about 250 milliseconds.
10. Show a results popover.
11. Show loading, empty, and error states.
12. Clicking a task result should switch to board and open the task drawer.
13. Clicking a goal result should switch to goals.
14. Add tests for ranking and empty query behavior.

**Suggested Files**

- `backend/src/BuildAsana.Application/Work/SearchService.cs`
- `frontend/src/components/GlobalSearch.tsx`

## 14. Notification Center

**User Story**

As a user, I want a notification center so I can track mentions, approvals, assignments, and automation alerts.

**Why It Matters**

Notifications are a central enterprise workflow and teach read/unread state plus event creation.

**Acceptance Criteria**

- Users can view notifications addressed to them.
- Notifications include type, message, entity reference, created date, and read status.
- Users can mark one notification or all notifications as read.
- Notifications are created for mentions, assignments, approvals, and automation alerts.

**Implementation Plan**

1. Add `Notification` entity if it was not already created for mentions.
2. Add enum `NotificationType`.
3. Add repository methods to list, save, and update notifications.
4. Add application service methods: list notifications, mark read, mark all read.
5. Add notification creation calls when assigning tasks, adding mentions, requesting approval, and running automations.
6. Add endpoints under `/api/work/notifications`.
7. Add notification DTOs and frontend types.
8. Create `NotificationsPopover.tsx`.
9. Wire the topbar bell button to open the popover.
10. Show unread count badge.
11. Add "Mark all read" action.
12. Add empty state.
13. Add tests for unread count and mark-read behavior.

**Suggested Files**

- `backend/src/BuildAsana.Domain/Work/Notification.cs`
- `frontend/src/components/NotificationsPopover.tsx`

## 15. Webhook Integrations

**User Story**

As an admin, I want webhook integrations so external systems can react to task and project events.

**Why It Matters**

Webhooks teach secure outbound integration design, event payloads, retries, and failure tracking.

**Acceptance Criteria**

- Admins can register webhook URLs for selected event types.
- Events produce webhook delivery records.
- Failed deliveries are stored with status and error message.
- Webhook secrets are not returned in API responses.
- Actual network sending can be stubbed in the first version.

**Implementation Plan**

1. Add `WebhookSubscription` entity with `Url`, `Secret`, `EventTypes`, and `IsEnabled`.
2. Add `WebhookDelivery` entity with `SubscriptionId`, `EventType`, `Payload`, `StatusCode`, `Error`, and `AttemptedAt`.
3. Add repository methods for subscriptions and deliveries.
4. Add `IWebhookDispatcher` abstraction in the application layer.
5. Create a fake dispatcher in infrastructure that records deliveries without sending network requests.
6. Add admin service methods to create/list/disable subscriptions.
7. Do not return the secret in `WebhookSubscriptionDto`.
8. When audit-worthy events occur, call the dispatcher with event data.
9. Add endpoints under `/api/work/webhooks`.
10. Add frontend integration settings page.
11. Add a form for URL, event types, and secret.
12. Add a table of recent delivery attempts.
13. Add tests that verify a task status change creates a delivery.

**Suggested Files**

- `backend/src/BuildAsana.Application/Integrations/IWebhookDispatcher.cs`
- `backend/src/BuildAsana.Infrastructure/FakeWebhookDispatcher.cs`
- `frontend/src/features/settings/WebhooksView.tsx`

## 16. Import Tasks From CSV

**User Story**

As a project manager, I want to import tasks from CSV so existing work can be moved into the system quickly.

**Why It Matters**

Imports teach validation, batch operations, previews, and partial failure handling.

**Acceptance Criteria**

- User can upload or paste CSV content.
- System previews parsed tasks before import.
- Invalid rows show row-level errors.
- User can import only valid rows.
- Imported tasks are audited.

**Implementation Plan**

1. Define expected columns: `title`, `description`, `assigneeEmail`, `priority`, `dueDate`, `estimateHours`, and `tags`.
2. Add DTOs `TaskImportPreviewRequest`, `TaskImportRowPreviewDto`, and `TaskImportCommitRequest`.
3. Add a CSV parsing helper in the application layer.
4. Use a real CSV parser later; for first version, keep parsing simple but document limitations.
5. Validate required fields and enum values.
6. Match assignees by email.
7. Return preview rows with either parsed task data or errors.
8. Add commit method that accepts valid preview rows or original CSV plus row indexes.
9. Save each valid task and audit import count.
10. Add endpoints `/api/work/projects/{projectId}/task-imports/preview` and `/commit`.
11. In React, add import button to board toolbar.
12. Add textarea or file input.
13. Show preview table with valid/invalid row status.
14. Add commit button disabled when there are no valid rows.
15. Add tests for valid rows, invalid priority, missing title, and unknown assignee.

**Suggested Files**

- `backend/src/BuildAsana.Application/Imports/TaskCsvImporter.cs`
- `frontend/src/features/tasks/TaskImportPanel.tsx`

## 17. Export Portfolio Report

**User Story**

As an executive stakeholder, I want to export a portfolio report so I can share progress outside the app.

**Why It Matters**

Reports teach server-side read models and simple file generation without overcomplicating the app.

**Acceptance Criteria**

- User can export dashboard data as CSV.
- Export includes project health, workload, goals, and at-risk tasks.
- The filename includes the export date.
- Export action is audited.

**Implementation Plan**

1. Add service method `ExportPortfolioReportAsync`.
2. Create a DTO or string result containing CSV content and filename.
3. Reuse dashboard calculation logic rather than duplicating it.
4. Add a helper to escape CSV values correctly.
5. Include sections separated by blank lines or a `Section` column.
6. Add endpoint `/api/work/reports/portfolio.csv`.
7. Return `text/csv` with a content-disposition filename.
8. Add audit event `report.exported`.
9. In React, add an Export button to the dashboard.
10. Implement download by setting `window.location.href` to the report endpoint or fetching a blob.
11. Add disabled/loading state during export if using fetch.
12. Add tests for CSV escaping and included sections.

**Suggested Files**

- `backend/src/BuildAsana.Application/Reports/PortfolioReportExporter.cs`
- `frontend/src/features/dashboard/ExportReportButton.tsx`

## 18. Team Directory And Roles

**User Story**

As an admin, I want to manage team members and roles so access can match responsibility.

**Why It Matters**

Role management is foundational enterprise behavior and gives practice with access control and admin UI.

**Acceptance Criteria**

- Admins can view all members.
- Admins can add a member with name, email, role, and capacity.
- Admins can change role and capacity.
- Non-admin users cannot change roles.
- Role changes are audited.

**Implementation Plan**

1. Add domain methods to `Member`: update profile, update role, update capacity.
2. Add repository methods to save members.
3. Add DTOs and request records for creating and updating members.
4. Add service methods `CreateMemberAsync` and `UpdateMemberAsync`.
5. Require admin permissions for role changes.
6. Allow managers to update capacity but not role, if desired.
7. Validate email format enough for learning, such as checking for `@`.
8. Add endpoints under `/api/work/members`.
9. Add a settings or directory nav item in React.
10. Create `TeamDirectoryView.tsx`.
11. Show a table with name, email, role, capacity, and utilization.
12. Add inline edit controls for role and capacity.
13. Show permission errors returned from the API.
14. Add tests for admin role change, contributor rejection, and invalid email.

**Suggested Files**

- `backend/src/BuildAsana.Domain/Work/Member.cs`
- `frontend/src/features/team/TeamDirectoryView.tsx`

## 19. Workspace Audit Filters

**User Story**

As an admin, I want to filter audit events so I can investigate security and workflow changes quickly.

**Why It Matters**

Audit filtering teaches query parameters, date ranges, and large-list UI patterns.

**Acceptance Criteria**

- Audit events can be filtered by actor, action, entity type, and date range.
- Results are sorted newest first.
- Empty results show a useful empty state.
- Filters are reflected in the URL query string on the frontend.

**Implementation Plan**

1. Add `AuditQuery` request object with optional fields.
2. Update repository or service method to accept audit filters.
3. Keep filtering in the application layer for the in-memory version.
4. Add endpoint query params to `/api/work/audit`.
5. Validate date ranges so start is not after end.
6. Update `AuditEventDto` if more display fields are needed.
7. In React, create filter controls on the audit view.
8. Add actor select from members.
9. Add action text input or select from known actions.
10. Add date range inputs.
11. Use `URLSearchParams` to sync filters into the browser URL.
12. Refetch audit data when filters change.
13. Add "Clear filters" button.
14. Add tests for actor, action, entity type, and date filters.

**Suggested Files**

- `backend/src/BuildAsana.Application/Work/AuditQuery.cs`
- `frontend/src/features/audit/AuditFilters.tsx`

## 20. Tenant-Aware Workspaces

**User Story**

As an enterprise admin, I want workspace data isolated by tenant so multiple organizations can use the system safely.

**Why It Matters**

Tenant isolation is one of the most important enterprise architecture concepts. This feature should be built carefully because it affects every query and write.

**Acceptance Criteria**

- Projects, tasks, goals, automations, members, and audit events belong to a tenant.
- Requests include a tenant ID from a header in the demo version.
- Users can only access data from their tenant.
- Audit events include tenant ID.
- Existing seed data is assigned to at least one tenant.

**Implementation Plan**

1. Add a `TenantId` property to tenant-owned entities.
2. Start with `Project`, `WorkTask`, `Goal`, `AutomationRule`, `Member`, and `AuditEvent`.
3. Update constructors to require tenant ID.
4. Update DTOs to include tenant ID only where useful for admin/debug views.
5. Extend `CurrentUser` with `TenantId`.
6. Update `HttpExtensions.ToCurrentUser()` to read `X-Tenant-Id`, defaulting to a known demo tenant.
7. Update repository interfaces so list/get methods take tenant ID where needed.
8. Update in-memory repository dictionaries and filtering to respect tenant ID.
9. Update service methods to pass `user.TenantId` to repository methods.
10. For read-only methods that do not currently take `CurrentUser`, decide whether they should. Most workspace reads should now accept current user.
11. Update all API endpoints to pass `context.ToCurrentUser()` into service reads.
12. Add tenant ID to audit events.
13. Seed a second tenant with a small separate data set.
14. Add tests proving tenant A cannot read tenant B projects or tasks.
15. Add frontend demo tenant switcher in development mode.
16. When switching tenants, reload workspace data with `X-Tenant-Id`.
17. Document this as demo tenant isolation, not production authentication.
18. Later production step: derive tenant from authenticated identity claims instead of headers.

**Suggested Files**

- `backend/src/BuildAsana.Application/Security/CurrentUser.cs`
- `backend/src/BuildAsana.Api/HttpExtensions.cs`
- `backend/src/BuildAsana.Application/Abstractions/IWorkManagementRepository.cs`
- `backend/src/BuildAsana.Infrastructure/InMemoryWorkManagementRepository.cs`
