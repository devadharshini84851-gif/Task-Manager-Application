export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  userId: number;
  email: string;
  role: string;
  firstTimeLogin: boolean;
}

export interface ChangePasswordRequest {
  newPassword: string;
}

export interface UserResponse {
  id: number;
  fullName: string;
  email: string;
  role: string;
  isActive: boolean;
  firstTimeLogin: boolean;
  createdAt: string;
}

export interface CreateUser {
  fullName: string;
  email: string;
  password: string;
  role: string;
}

export interface UpdateUser {
  fullName?: string;
  isActive?: boolean;
}

export interface UserSummary {
  adminCount: number;
  creatorCount: number;
  assigneeCount: number;
  activeCount: number;
  inactiveCount: number;
  firstTimeLoginTrueCount: number;
  firstTimeLoginFalseCount: number;
  experiences: UserExperience[];
}

export interface UserExperience {
  userId: number;
  experienceInDays: number;
}

export interface UserStats {
  totalLogs: number;
  totalTasks: number;
  toDoCount: number;
  inProgressCount: number;
  doneCount: number;
  approvedCount: number;
  role: string;
}
