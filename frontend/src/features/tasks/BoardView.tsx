import { CalendarDays, MessageSquare, ShieldCheck } from "lucide-react";
import type { TaskStatus, WorkTask, WorkspaceData } from "../../lib/types";

const statuses: TaskStatus[] = ["Backlog", "Planned", "InProgress", "InReview", "Blocked", "Done"];

export function BoardView({ data, onStatusChange }: { data: WorkspaceData; onStatusChange: (taskId: string, status: TaskStatus) => void }) {
  return (
    <section className="board">
      {statuses.map(status => {
        const columnTasks = data.tasks.filter(task => task.status === status);
        return (
          <div className="board-column" key={status}>
            <header>
              <strong>{formatStatus(status)}</strong>
              <span>{columnTasks.length}</span>
            </header>
            <div className="task-stack">
              {columnTasks.map(task => (
                <TaskCard key={task.id} data={data} task={task} onStatusChange={onStatusChange} />
              ))}
            </div>
          </div>
        );
      })}
    </section>
  );
}

function TaskCard({ data, task, onStatusChange }: { data: WorkspaceData; task: WorkTask; onStatusChange: (taskId: string, status: TaskStatus) => void }) {
  const assignee = data.members.find(member => member.id === task.assigneeId);
  const project = data.projects.find(candidate => candidate.id === task.projectId);

  return (
    <article className={`task-card priority-${task.priority.toLowerCase()}`}>
      <div className="task-card-header">
        <span className="pill">{task.priority}</span>
        {task.requiresApproval && <span className="approval"><ShieldCheck size={14} /> Approval</span>}
      </div>
      <h2>{task.title}</h2>
      <p>{task.description}</p>
      <div className="tag-row">
        {task.tags.map(tag => <span key={tag}>{tag}</span>)}
      </div>
      <div className="task-meta">
        <span><CalendarDays size={14} /> {task.dueDate ?? "No date"}</span>
        <span><MessageSquare size={14} /> {task.commentCount}</span>
      </div>
      <div className="task-footer">
        <div>
          <strong>{assignee?.displayName ?? "Unassigned"}</strong>
          <span>{project?.name ?? "Unknown project"}</span>
        </div>
        <select value={task.status} onChange={event => onStatusChange(task.id, event.target.value as TaskStatus)} aria-label={`Move ${task.title}`}>
          {statuses.map(status => <option key={status} value={status}>{formatStatus(status)}</option>)}
        </select>
      </div>
    </article>
  );
}

function formatStatus(status: TaskStatus) {
  return status.replace(/([A-Z])/g, " $1").trim();
}
