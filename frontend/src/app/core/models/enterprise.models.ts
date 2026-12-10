export type PayrollRunStatus = 'Draft' | 'Reviewed' | 'Finalized' | 'Paid';
export type AdjustmentType = 'Overtime' | 'Bonus' | 'UnpaidLeave';
export type LeaveType = 'Annual' | 'Sick' | 'Unpaid';
export type LeaveStatus = 'Pending' | 'Approved' | 'Rejected';
export type LoanStatus = 'Active' | 'PaidOff' | 'Cancelled';
export type DocumentCategory = 'Contract' | 'NationalId' | 'Certificate' | 'Other';
export type AssetStatus = 'Available' | 'Assigned' | 'Maintenance';
export type TerminationReason = 'Resignation' | 'Termination';
export type ImportBatchStatus = 'Queued' | 'Processing' | 'Completed' | 'Failed';

export interface PayrollAdjustment {
  id: string;
  employeeId: string;
  payPeriod: string;
  type: AdjustmentType;
  description: string;
  amount: number;
  createdAtUtc: string;
}

export interface CreatePayrollAdjustmentPayload {
  employeeId: string;
  payPeriod: string;
  type: AdjustmentType;
  description: string;
  amount: number;
}

export interface PayslipSnapshotSummary {
  id: string;
  employeeId: string;
  employeeName: string;
  employeeEmail: string;
  department: string;
  jobTitle: string;
  isProrated: boolean;
  baseMonthlySalary: number;
  proratedBaseSalary: number;
  totalAllowances: number;
  totalAdjustmentEarnings: number;
  grossSalary: number;
  incomeTax: number;
  socialInsurance: number;
  totalOtherDeductions: number;
  netSalary: number;
}

export interface PayrollRunSummary {
  id: string;
  payPeriod: string;
  status: PayrollRunStatus;
  employeeCount: number;
  totalGross: number;
  totalIncomeTax: number;
  totalSocialInsurance: number;
  totalOtherDeductions: number;
  totalNet: number;
  createdByEmail: string;
  createdAtUtc: string;
  finalizedAtUtc: string | null;
  paidAtUtc: string | null;
}

export interface PayrollRunDetail extends PayrollRunSummary {
  snapshots: PayslipSnapshotSummary[];
}

export interface TaxBracketConfig {
  label: string;
  upTo: number | null;
  rate: number;
}

export interface PayrollConfiguration {
  id: string;
  currency: string;
  socialInsuranceRate: number;
  socialInsuranceCap: number | null;
  taxBrackets: TaxBracketConfig[];
  effectiveFromUtc: string;
  updatedAtUtc: string;
  updatedByEmail: string;
}

export interface UpdatePayrollConfigurationPayload {
  currency: string;
  socialInsuranceRate: number;
  socialInsuranceCap: number | null;
  taxBrackets: TaxBracketConfig[];
}

export interface DepartmentPayrollBreakdown {
  department: string;
  employeeCount: number;
  totalGross: number;
  totalNet: number;
  totalTax: number;
  totalSocialInsurance: number;
}

export interface PayrollAnalytics {
  payPeriod: string;
  currency: string;
  fromFinalizedRun: boolean;
  activeEmployees: number;
  inactiveEmployees: number;
  totalGrossPayroll: number;
  totalNetPayroll: number;
  totalIncomeTax: number;
  totalSocialInsurance: number;
  totalOtherDeductions: number;
  averageNetSalary: number;
  departments: DepartmentPayrollBreakdown[];
}

export interface AuditLogEntry {
  id: string;
  actorEmail: string;
  action: string;
  entityType: string;
  entityId: string;
  summary: string;
  occurredAtUtc: string;
}

export interface ImportBatch {
  id: string;
  entityType: string;
  fileName: string;
  status: ImportBatchStatus;
  hangfireJobId: string | null;
  errorMessage: string | null;
  totalRows: number;
  succeededRows: number;
  failedRows: number;
  uploadedByEmail: string;
  createdAtUtc: string;
  completedAtUtc: string | null;
}

export interface ImportProgressNotification {
  batchId: string;
  fileName: string;
  status: ImportBatchStatus;
  processedRows: number;
  totalRows: number;
  succeededRows: number;
  failedRows: number;
  uploadedByEmail: string;
  message: string | null;
}

export interface PublicHoliday {
  id: string;
  name: string;
  date: string;
  isRecurring: boolean;
}

export interface LeaveRequest {
  id: string;
  employeeId: string;
  employeeName: string;
  leaveType: LeaveType;
  startDate: string;
  endDate: string;
  daysCount: number;
  reason: string;
  status: LeaveStatus;
  reviewedByEmail: string | null;
  reviewedAtUtc: string | null;
  createdAtUtc: string;
}

export interface Branch {
  id: string;
  code: string;
  name: string;
  city: string;
  country: string;
}

export interface DepartmentEntity {
  id: string;
  code: string;
  name: string;
  costCenter: string;
}

export interface JobTitleEntity {
  id: string;
  code: string;
  title: string;
}

export interface OrgChartNode {
  employeeId: string;
  fullName: string;
  jobTitle: string;
  department: string;
  managerId: string | null;
  directReports: OrgChartNode[];
}

export interface EmployeeLoan {
  id: string;
  employeeId: string;
  employeeName: string;
  title: string;
  principalAmount: number;
  monthlyInstallment: number;
  remainingBalance: number;
  startPayPeriod: string;
  status: LoanStatus;
  createdAtUtc: string;
}

export interface NotificationLog {
  id: string;
  employeeId: string | null;
  recipientEmail: string;
  subject: string;
  bodyPreview: string;
  status: string;
  createdAtUtc: string;
}

export interface EmployeeDocument {
  id: string;
  employeeId: string;
  title: string;
  category: DocumentCategory;
  fileName: string;
  expiresOn: string | null;
  uploadedAtUtc: string;
}

export interface CompanyAsset {
  id: string;
  assetTag: string;
  name: string;
  category: string;
  assignedEmployeeId: string | null;
  assignedEmployeeName: string | null;
  assignedAtUtc: string | null;
  status: AssetStatus;
}

export interface EosbCalculation {
  employeeId: string;
  employeeName: string;
  hireDate: string;
  terminationDate: string;
  reason: TerminationReason;
  baseMonthlySalary: number;
  yearsOfService: number;
  firstFiveYearsAmount: number;
  subsequentYearsAmount: number;
  entitlementMultiplier: number;
  totalGratuityAmount: number;
  currency: string;
}

