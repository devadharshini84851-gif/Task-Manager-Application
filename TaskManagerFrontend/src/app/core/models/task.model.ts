export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface TaskDto {
  id: number;
  title: string;
  description: string;
  categoryTag: string;
  priority: string;
  status: string;
  deadline: string;
  createdAt: string;
  updatedAt: string | null;
  creatorId: number;
  assigneeId: number;
  creatorName: string;
  assigneeName: string;
  assigneeIds: number[];
  assigneeNames: string[];
  isDeleted: boolean;
  deletedAt: string | null;
  totalHours: number;
  isFrozen: boolean;
}

export interface TaskSummary {
  totalTasks: number;
  toDoCount: number;
  inProgressCount: number;
  doneCount: number;
  approvedCount: number;
  overdueCount: number;
  role: string;
}

export interface UpdateTask {
  status?: string;
  comment?: string;
  isIssueRaised?: boolean;
  isFreezeToggle?: boolean;
  title?: string;
  description?: string;
  priority?: string;
  deadline?: string;
}

export interface CreateTask {
  title: string;
  description: string;
  categoryTag: string;
  priority: string;
  deadline: string;
  assigneeId: number;
  assigneeIds?: number[];
  comment?: string;
}
