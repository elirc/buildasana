export type WorkspaceRole = "Viewer" | "Contributor" | "Manager" | "Admin";
export type TaskStatus = "Backlog" | "Planned" | "InProgress" | "InReview" | "Blocked" | "Done";
export type TaskPriority = "Low" | "Medium" | "High" | "Critical";

export type Member = {
  id: string;
  displayName: string;
  email: string;
  role: WorkspaceRole;
  weeklyCapacityHours: number;
};

export type Project = {
  id: string;
  name: string;
  description: string;
  ownerId: string;
  sections: string[];
  updatedAt: string;
};

export type WorkTask = {
  id: string;
  projectId: string;
  title: string;
  description: string;
  assigneeId: string;
  status: TaskStatus;
  priority: TaskPriority;
  dueDate: string | null;
  estimateHours: number;
  requiresApproval: boolean;
  tags: string[];
  dependencyIds: string[];
  commentCount: number;
  updatedAt: string;
};

export type Goal = {
  id: string;
  title: string;
  metricName: string;
  currentValue: number;
  targetValue: number;
  progress: number;
  ownerId: string;
};

export type AutomationRule = {
  id: string;
  name: string;
  projectId: string;
  trigger: string;
  action: string;
  actionValue: string;
  isEnabled: boolean;
};

export type AuditEvent = {
  id: string;
  actorId: string;
  action: string;
  entityType: string;
  entityId: string;
  metadata: string;
  createdAt: string;
};

export type Workload = {
  memberId: string;
  displayName: string;
  assignedEstimateHours: number;
  weeklyCapacityHours: number;
  utilization: number;
};

export type ProjectHealth = {
  projectId: string;
  projectName: string;
  openTasks: number;
  blockedTasks: number;
  overdueTasks: number;
};

export type Dashboard = {
  totalTasks: number;
  atRiskTasks: number;
  blockedTasks: number;
  completionRate: number;
  workload: Workload[];
  projectHealth: ProjectHealth[];
};

export type WorkspaceData = {
  members: Member[];
  projects: Project[];
  tasks: WorkTask[];
  goals: Goal[];
  automations: AutomationRule[];
  audit: AuditEvent[];
  dashboard: Dashboard;
};
