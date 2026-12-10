export type EmployeeStatus = 'Active' | 'Inactive';

export interface Allowance {
  id: string;
  name: string;
  amount: number;
  isTaxable: boolean;
}

export interface OtherDeduction {
  id: string;
  name: string;
  amount: number;
}

export interface AllowanceInput {
  name: string;
  amount: number;
  isTaxable: boolean;
}

export interface OtherDeductionInput {
  name: string;
  amount: number;
}

export interface Employee {
  id: string;
  fullName: string;
  email: string;
  jobTitle: string;
  department: string;
  hireDate: string; // yyyy-MM-dd
  baseMonthlySalary: number;
  status: EmployeeStatus;
  allowances: Allowance[];
  otherDeductions: OtherDeduction[];
  createdAtUtc: string;
  updatedAtUtc: string | null;
  branchId?: string | null;
  departmentId?: string | null;
  jobTitleId?: string | null;
  managerId?: string | null;
  bankName?: string | null;
  iban?: string | null;
  bankAccountNumber?: string | null;
}

export interface SaveEmployeePayload {
  fullName: string;
  email: string;
  jobTitle: string;
  department: string;
  hireDate: string;
  baseMonthlySalary: number;
  status: EmployeeStatus;
  allowances: AllowanceInput[];
  otherDeductions: OtherDeductionInput[];
  createLoginAccount?: boolean;
  initialPassword?: string | null;
  branchId?: string | null;
  departmentId?: string | null;
  jobTitleId?: string | null;
  managerId?: string | null;
  bankName?: string | null;
  iban?: string | null;
  bankAccountNumber?: string | null;
}

export interface EmployeeQuery {
  pageNumber: number;
  pageSize: number;
  searchTerm?: string;
  department?: string;
  status?: EmployeeStatus | '';
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

