export type UserRole =
  | 'HR'
  | 'Employee'
  | 'PayrollClerk'
  | 'FinanceApprover'
  | 'DepartmentManager';

export interface UserInfo {
  id: string;
  email: string;
  fullName: string;
  role: UserRole;
  employeeId: string | null;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserInfo;
  refreshToken?: string;
}

export interface ChangePasswordPayload {
  currentPassword: string;
  newPassword: string;
}
