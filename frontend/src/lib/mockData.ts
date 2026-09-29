import type { AuditEvent, AutomationRule, Dashboard, Goal, Member, Project, WorkTask, WorkspaceData } from "./types";

export const members: Member[] = [
  { id: "m1", displayName: "Maya Chen", email: "maya@buildasana.local", role: "Admin", weeklyCapacityHours: 36 },
  { id: "m2", displayName: "Theo Brooks", email: "theo@buildasana.local", role: "Manager", weeklyCapacityHours: 34 },
  { id: "m3", displayName: "Priya Shah", email: "priya@buildasana.local", role: "Contributor", weeklyCapacityHours: 32 },
  { id: "m4", displayName: "Jordan Lee", email: "jordan@buildasana.local", role: "Contributor", weeklyCapacityHours: 30 }
];

export const projects: Project[] = [
  {
    id: "p1",
    name: "Enterprise Launch Command Center",
    description: "Cross-functional launch plan for a regulated enterprise rollout.",
    ownerId: "m2",
    sections: ["Backlog", "Doing", "Review", "Done"],
    updatedAt: new Date().toISOString()
  },
  {
    id: "p2",
    name: "Workflow Intelligence Platform",
    description: "Automation, capacity, and executive reporting improvements.",
    ownerId: "m1",
    sections: ["Backlog", "Doing", "Review", "Done"],
    updatedAt: new Date().toISOString()
  }
];

export const tasks: WorkTask[] = [
  {
    id: "t1",
    projectId: "p1",
    title: "Finalize SOC 2 customer evidence room",
    description: "Collect security artifacts and publish customer-facing trust packet.",
    assigneeId: "m3",
    status: "InProgress",
    priority: "Critical",
    dueDate: daysFromNow(7),
    estimateHours: 18,
    requiresApproval: false,
    tags: ["security", "launch"],
    dependencyIds: [],
    commentCount: 5,
    updatedAt: new Date().toISOString()
  },
  {
    id: "t2",
    projectId: "p1",
    title: "Legal review for enterprise MSA redlines",
    description: "Complete approval workflow with finance and legal stakeholders.",
    assigneeId: "m2",
    status: "Blocked",
    priority: "High",
    dueDate: daysFromNow(2),
    estimateHours: 10,
    requiresApproval: true,
    tags: ["legal", "approval"],
    dependencyIds: [],
    commentCount: 8,
    updatedAt: new Date().toISOString()
  },
  {
    id: "t3",
    projectId: "p2",
    title: "Ship workload heatmap API",
    description: "Expose capacity utilization by member and project health.",
    assigneeId: "m4",
    status: "InReview",
    priority: "High",
    dueDate: daysFromNow(5),
    estimateHours: 14,
    requiresApproval: false,
    tags: ["analytics", "api"],
    dependencyIds: [],
    commentCount: 3,
    updatedAt: new Date().toISOString()
  },
  {
    id: "t4",
    projectId: "p2",
    title: "Design rule builder UX",
    description: "Let managers author common automation recipes without code.",
    assigneeId: "m3",
    status: "Planned",
    priority: "Medium",
    dueDate: daysFromNow(12),
    estimateHours: 22,
    requiresApproval: false,
    tags: ["automation", "ux"],
    dependencyIds: ["t3"],
    commentCount: 2,
    updatedAt: new Date().toISOString()
  },
  {
    id: "t5",
    projectId: "p2",
    title: "Create executive OKR dashboard",
    description: "Show goal progress, risk, and portfolio health in one screen.",
    assigneeId: "m1",
    status: "Done",
    priority: "High",
    dueDate: daysFromNow(-1),
    estimateHours: 16,
    requiresApproval: false,
    tags: ["goals", "reporting"],
    dependencyIds: [],
    commentCount: 6,
    updatedAt: new Date().toISOString()
  }
];

export const goals: Goal[] = [
  { id: "g1", title: "Raise enterprise launch readiness", metricName: "Readiness score", currentValue: 72, targetValue: 95, progress: 0.76, ownerId: "m2" },
  { id: "g2", title: "Reduce manual status chasing", metricName: "Automated updates", currentValue: 46, targetValue: 120, progress: 0.38, ownerId: "m1" }
];

export const automations: AutomationRule[] = [
  { id: "a1", name: "Create approval when launch task is commented", projectId: "p1", trigger: "CommentAdded", action: "CreateApproval", actionValue: "approval-required", isEnabled: true },
  { id: "a2", name: "Route blocked work to manager queue", projectId: "p2", trigger: "StatusChanged", action: "AddFollower", actionValue: "manager", isEnabled: true }
];

export const audit: AuditEvent[] = [
  { id: "e1", actorId: "m1", action: "task.status_changed", entityType: "WorkTask", entityId: "t2", metadata: "Blocked", createdAt: daysFromNow(-1) },
  { id: "e2", actorId: "m2", action: "automation.executed", entityType: "AutomationRule", entityId: "a1", metadata: "approval-required", createdAt: daysFromNow(-2) }
];

export function createMockWorkspaceData(): WorkspaceData {
  return {
    members,
    projects,
    tasks,
    goals,
    automations,
    audit,
    dashboard: createDashboard(tasks)
  };
}

export function createDashboard(sourceTasks: WorkTask[]): Dashboard {
  const activeTasks = sourceTasks.filter(task => task.status !== "Done");
  const done = sourceTasks.filter(task => task.status === "Done").length;
  return {
    totalTasks: sourceTasks.length,
    atRiskTasks: sourceTasks.filter(task => task.status === "Blocked" || isOverdue(task)).length,
    blockedTasks: sourceTasks.filter(task => task.status === "Blocked").length,
    completionRate: sourceTasks.length === 0 ? 0 : done / sourceTasks.length,
    workload: members.map(member => {
      const assignedEstimateHours = activeTasks.filter(task => task.assigneeId === member.id).reduce((sum, task) => sum + task.estimateHours, 0);
      return {
        memberId: member.id,
        displayName: member.displayName,
        assignedEstimateHours,
        weeklyCapacityHours: member.weeklyCapacityHours,
        utilization: Number((assignedEstimateHours / member.weeklyCapacityHours).toFixed(2))
      };
    }),
    projectHealth: projects.map(project => {
      const projectTasks = sourceTasks.filter(task => task.projectId === project.id);
      return {
        projectId: project.id,
        projectName: project.name,
        openTasks: projectTasks.filter(task => task.status !== "Done").length,
        blockedTasks: projectTasks.filter(task => task.status === "Blocked").length,
        overdueTasks: projectTasks.filter(isOverdue).length
      };
    })
  };
}

function isOverdue(task: WorkTask): boolean {
  return Boolean(task.dueDate && task.status !== "Done" && new Date(task.dueDate) < new Date());
}

function daysFromNow(days: number): string {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return date.toISOString().slice(0, 10);
}
