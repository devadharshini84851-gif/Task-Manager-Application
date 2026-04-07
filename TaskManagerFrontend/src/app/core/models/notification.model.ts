export interface NotificationItem {
  id: number;
  message: string;
  type: string;
  referenceId: number | null;
  isRead: boolean;
  createdAt: string;
}
