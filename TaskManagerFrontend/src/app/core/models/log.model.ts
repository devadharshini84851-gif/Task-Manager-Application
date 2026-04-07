export interface LogResponse {
  id: number;
  taskItemId: number;
  actionType: string;
  previousStatus: string | null;
  currentStatus: string;
  comment: string;
  updatedByUserId: number;
  updatedAt: string;
  timeTakenHours: number | null;
}

export interface LogSummary {
  totalLogs: number;
  createdToToDoCount: number;
  toDoToInProgressCount: number;
  inProgressToDoneCount: number;
  doneToApprovedCount: number;
}
