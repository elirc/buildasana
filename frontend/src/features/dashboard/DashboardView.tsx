import { AlertTriangle, BarChart3, CheckCircle2, Clock3 } from "lucide-react";
import type { LucideIcon } from "lucide-react";
import type { WorkspaceData } from "../../lib/types";

export function DashboardView({ data }: { data: WorkspaceData }) {
  const { dashboard } = data;

  return (
    <section className="dashboard-layout">
      <div className="metric-grid">
        <Metric label="Total work" value={dashboard.totalTasks.toString()} tone="blue" icon={BarChart3} />
        <Metric label="Completion" value={`${Math.round(dashboard.completionRate * 100)}%`} tone="green" icon={CheckCircle2} />
        <Metric label="At risk" value={dashboard.atRiskTasks.toString()} tone="amber" icon={AlertTriangle} />
        <Metric label="Blocked" value={dashboard.blockedTasks.toString()} tone="red" icon={Clock3} />
      </div>

      <div className="content-grid two">
        <article className="panel">
          <div className="section-heading">
            <p className="eyebrow">Capacity</p>
            <h2>Workload heatmap</h2>
          </div>
          <div className="stack">
            {dashboard.workload.map(member => (
              <div className="workload-row" key={member.memberId}>
                <div>
                  <strong>{member.displayName}</strong>
                  <span>{member.assignedEstimateHours}h assigned / {member.weeklyCapacityHours}h capacity</span>
                </div>
                <div className="progress-track small">
                  <div className={member.utilization > 0.85 ? "danger" : ""} style={{ width: `${Math.min(member.utilization * 100, 100)}%` }} />
                </div>
              </div>
            ))}
          </div>
        </article>

        <article className="panel">
          <div className="section-heading">
            <p className="eyebrow">Portfolio</p>
            <h2>Project health</h2>
          </div>
          <div className="stack">
            {dashboard.projectHealth.map(project => (
              <div className="health-row" key={project.projectId}>
                <strong>{project.projectName}</strong>
                <div>
                  <span>{project.openTasks} open</span>
                  <span>{project.blockedTasks} blocked</span>
                  <span>{project.overdueTasks} overdue</span>
                </div>
              </div>
            ))}
          </div>
        </article>
      </div>
    </section>
  );
}

function Metric({ label, value, tone, icon: Icon }: { label: string; value: string; tone: string; icon: LucideIcon }) {
  return (
    <article className={`metric-card ${tone}`}>
      <div>
        <span>{label}</span>
        <strong>{value}</strong>
      </div>
      <Icon size={22} />
    </article>
  );
}
