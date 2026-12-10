export interface PayslipLineItem {
  name: string;
  amount: number;
  isTaxable: boolean;
}

export interface TaxBracketBreakdown {
  label: string;
  bracketFrom: number;
  bracketTo: number | null;
  rate: number;
  taxableAmountInBracket: number;
  taxAmount: number;
}

export interface Payslip {
  employeeId: string;
  employeeName: string;
  employeeEmail: string;
  jobTitle: string;
  department: string;
  hireDate: string;
  payPeriod: string;
  currency: string;
  roundingRule: string;
  baseMonthlySalary: number;
  allowances: PayslipLineItem[];
  totalAllowances: number;
  grossSalary: number;
  taxableIncome: number;
  taxBreakdown: TaxBracketBreakdown[];
  incomeTax: number;
  socialInsuranceRate: number;
  socialInsuranceCap: number | null;
  socialInsuranceCapApplied: boolean;
  socialInsurance: number;
  otherDeductions: PayslipLineItem[];
  totalOtherDeductions: number;
  totalDeductions: number;
  netSalary: number;
  generatedAtUtc: string;
  proratedBaseSalary?: number;
  isProrated?: boolean;
  workedDays?: number;
  totalDaysInMonth?: number;
  adjustmentEarnings?: PayslipLineItem[];
  totalAdjustmentEarnings?: number;
  adjustmentDeductions?: PayslipLineItem[];
  totalAdjustmentDeductions?: number;
  isSnapshot?: boolean;
}
