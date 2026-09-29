import { Activity, Bell, Building2, CheckCircle2, Gauge, GitBranch, LayoutDashboard, LockKeyhole, Search, ShieldCheck, Sparkles } from "lucide-react";
import type { LucideIcon } from "lucide-react";
import { useEffect, useMemo, useState } from "react";
import { DashboardView } from "./features/dashboard/DashboardView";
import { BoardView } from "./features/tasks/BoardView";
import { applyLocalStatusChange, changeTaskStatus, loadWorkspaceData } from "./lib/api";
import type { TaskStatus, WorkspaceData } from "./lib/types";

type View = "dashboard" | "board" | "goals" | "automation" | "audit";

const navItems: Array<{ id: View; label: string; icon: LucideIcon }> = [
  { id: "dashboard", label: "Command Center", icon: LayoutDashboard },
  { id: "board", label: "Work Board", icon: CheckCircle2 },
  { id: "goals", label: "Goals", icon: Gauge },
  { id: "automation", label: "Automations", icon: GitBranch },
  { id: "audit", label: "Audit Trail", icon: ShieldCheck }
];

export function App() {
  const [activeView, setActiveView] = useState<View>("dashboard");
  const [workspace, setWorkspace] = useState<WorkspaceData | null>(null);
  const [source, setSource] = useState<"api" | "mock">("mock");
  const [isLoading, setIsLoading] = useState(true);
  const [writeError, setWriteError] = useState<string | null>(null);

  useEffect(() => {
    let isMounted = true;
    loadWorkspaceData().then(result => {
      if (isMounted) {
        setWorkspace(result.data);
        setSource(result.source);
        setIsLoading(false);
      }
    });

    return () => {
      isMounted = false;
    };
  }, []);

  const selectedProjectId = workspace?.projects[0]?.id ?? null;
  const activeProject = useMemo(() => workspace?.projects.find(project => project.id === selectedProjectId), [selectedProjectId, workspace?.projects]);

  async function handleStatusChange(taskId: string, status: TaskStatus) {
    if (!workspace) {
      return;
    }

    // Optimistic update: show the new status immediately, but remember what to go back to.
    const previous = workspace;
    setWriteError(null);
    setWorkspace(applyLocalStatusChange(workspace, taskId, status));

    const result = await changeTaskStatus(taskId, status);
    if (result.ok) {
      setWorkspace(current => current ? applyLocalStatusChange(current, result.task.id, result.task.status) : current);
      return;
    }

    // The server refused, or the network failed. Roll the optimistic change back and say so -
    // leaving it on screen would be the UI claiming a save that never happened.
    setWorkspace(previous);
    setWriteError(`Status change was not saved: ${result.error}`);
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-mark">B</div>
          <div>
            <strong>BuildAsana</strong>
            <span>Enterprise work OS</span>
          </div>
        </div>

        <nav className="nav-list" aria-label="Primary">
          {navItems.map(item => {
            const Icon = item.icon;
            return (
              <button key={item.id} className={activeView === item.id ? "nav-item active" : "nav-item"} onClick={() => setActiveView(item.id)} title={item.label}>
                <Icon size={18} />
                <span>{item.label}</span>
              </button>
            );
          })}
        </nav>

        <div className="compliance-box">
          <LockKeyhole size={18} />
          <div>
            <strong>Enterprise controls</strong>
            <span>RBAC, audit events, approval hooks, and automation rules are modeled in the API.</span>
          </div>
        </div>
      </aside>

      <main className="main-panel">
        <header className="topbar">
          <div>
            <p className="eyebrow">Workspace</p>
            <h1>{activeView === "board" && activeProject ? activeProject.name : "Portfolio operations"}</h1>
          </div>
          <div className="topbar-actions">
            <label className="search">
              <Search size={16} />
              <input placeholder="Search tasks, goals, owners" />
            </label>
            <button className="icon-button" aria-label="Notifications">
              <Bell size={18} />
            </button>
            <div className="data-source">
              <Activity size={16} />
              {source === "api" ? "Live API" : "Mock data"}
            </div>
          </div>
        </header>

        {writeError ? (
          <div className="write-error" role="alert">
            {writeError}
            <button type="button" onClick={() => setWriteError(null)}>Dismiss</button>
          </div>
        ) : null}

        {isLoading || !workspace ? (
          <section className="loading-state">
            <Sparkles size={22} />
            Preparing workspace...
          </section>
        ) : (
          <>
            {activeView === "dashboard" && <DashboardView data={workspace} />}
            {activeView === "board" && <BoardView data={workspace} onStatusChange={handleStatusChange} />}
            {activeView === "goals" && <GoalsView data={workspace} />}
            {activeView === "automation" && <AutomationView data={workspace} />}
            {activeView === "audit" && <AuditView data={workspace} />}
          </>
        )}
      </main>
    </div>
  );
}

function GoalsView({ data }: { data: WorkspaceData }) {
  return (
    <section className="content-grid two">
      {data.goals.map(goal => {
        const owner = data.members.find(member => member.id === goal.ownerId);
        return (
          <article className="goal-row" key={goal.id}>
            <div>
              <p className="eyebrow">{owner?.displayName ?? "Unassigned"}</p>
              <h2>{goal.title}</h2>
              <span>{goal.metricName}: {goal.currentValue} / {goal.targetValue}</span>
            </div>
            <div className="progress-track" aria-label={`${Math.round(goal.progress * 100)} percent complete`}>
              <div style={{ width: `${Math.round(goal.progress * 100)}%` }} />
            </div>
          </article>
        );
      })}
    </section>
  );
}

function AutomationView({ data }: { data: WorkspaceData }) {
  return (
    <section className="content-grid two">
      {data.automations.map(rule => {
        const project = data.projects.find(candidate => candidate.id === rule.projectId);
        return (
          <article className="automation-row" key={rule.id}>
            <GitBranch size={20} />
            <div>
              <h2>{rule.name}</h2>
              <p>{project?.name ?? "Unknown project"}</p>
              <span>{rule.trigger} -&gt; {rule.action} ({rule.actionValue})</span>
            </div>
            <strong className={rule.isEnabled ? "pill success" : "pill"}>{rule.isEnabled ? "Enabled" : "Paused"}</strong>
          </article>
        );
      })}
    </section>
  );
}

function AuditView({ data }: { data: WorkspaceData }) {
  return (
    <section className="audit-list">
      {data.audit.length === 0 && (
        <div className="empty-state">
          <Building2 size={22} />
          No audit events have been recorded yet.
        </div>
      )}
      {data.audit.map(event => {
        const actor = data.members.find(member => member.id === event.actorId);
        return (
          <article className="audit-row" key={event.id}>
            <ShieldCheck size={18} />
            <div>
              <strong>{event.action}</strong>
              <span>{actor?.displayName ?? event.actorId} changed {event.entityType} with metadata "{event.metadata}"</span>
            </div>
            <time>{new Date(event.createdAt).toLocaleDateString()}</time>
          </article>
        );
      })}
    </section>
  );
}
