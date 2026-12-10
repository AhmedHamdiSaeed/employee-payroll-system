export type PayrollRunStatus = 'Draft' | 'Finalized' | 'Paid';
export type AdjustmentType = 'Overtime' | 'Bonus' | 'UnpaidLeave';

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

