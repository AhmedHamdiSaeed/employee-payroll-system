import { provideLocationMocks } from '@angular/common/testing';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../app.routes';
import { authInterceptor } from '../core/interceptors/auth.interceptor';
import { problemDetailsInterceptor } from '../core/interceptors/problem-details.interceptor';
import { Employee, PagedResult } from '../core/models/employee.models';
import { Payslip } from '../core/models/payroll.models';
import { ToastService } from '../core/services/toast.service';
import { LoginComponent } from '../features/auth/login.component';
import { EmployeeDirectoryComponent } from '../features/employees/employee-directory.component';
import { PayslipViewComponent } from '../features/payslip/payslip-view.component';
import { currentYearMonth } from '../shared/validators/employee.validators';

async function flushMicrotasks(): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve, 0));
}

describe('Frontend End-to-End Integration Flows', () => {
  let httpMock: HttpTestingController;
  let router: Router;
  let toastService: ToastService;

  const mayaEmployee: Employee = {
    id: 'emp-maya',
    fullName: 'Maya Lin',
    email: 'maya.lin@payrollpro.local',
    jobTitle: 'Principal Backend Engineer',
    department: 'Engineering',
    hireDate: '2023-03-15',
    baseMonthlySalary: 6200,
    status: 'Active',
    allowances: [{ id: 'a1', name: 'Housing', amount: 600, isTaxable: true }],
    otherDeductions: [{ id: 'd1', name: 'Health Plan', amount: 120 }],
    createdAtUtc: '2026-01-01T00:00:00Z',
    updatedAtUtc: null
  };

  const mayaPayslip: Payslip = {
    employeeId: 'emp-maya',
    employeeName: 'Maya Lin',
    employeeEmail: 'maya.lin@payrollpro.local',
    jobTitle: 'Principal Backend Engineer',
    department: 'Engineering',
    hireDate: '2023-03-15',
    payPeriod: currentYearMonth(),
    currency: 'USD',
    roundingRule: 'AwayFromZero (2 decimal places)',
    baseMonthlySalary: 6200,
    allowances: [{ name: 'Housing', amount: 600, isTaxable: true }],
    totalAllowances: 600,
    grossSalary: 6800,
    taxableIncome: 6800,
    taxBreakdown: [
      { label: 'Personal Allowance (0%)', bracketFrom: 0, bracketTo: 1500, rate: 0, taxableAmountInBracket: 1500, taxAmount: 0 },
      { label: 'Standard Rate (10%)', bracketFrom: 1500, bracketTo: 4000, rate: 0.1, taxableAmountInBracket: 2500, taxAmount: 250 },
      { label: 'Upper Rate (20%)', bracketFrom: 4000, bracketTo: null, rate: 0.2, taxableAmountInBracket: 2800, taxAmount: 560 }
    ],
    incomeTax: 810,
    socialInsuranceRate: 0.08,
    socialInsuranceCap: 400,
    socialInsuranceCapApplied: true,
    socialInsurance: 400,
    otherDeductions: [{ name: 'Health Plan', amount: 120, isTaxable: false }],
    totalOtherDeductions: 120,
    totalDeductions: 1330,
    netSalary: 5470,
    generatedAtUtc: '2026-12-09T00:00:00Z'
  };

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      providers: [
        provideLocationMocks(),
        provideRouter(routes),
        provideHttpClient(withInterceptors([authInterceptor, problemDetailsInterceptor])),
        provideHttpClientTesting()
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    toastService = TestBed.inject(ToastService);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('HR flow: login -> guarded directory load with Bearer token -> navigate to employee payslip', async () => {
    const harness = await RouterTestingHarness.create();
    const loginCmp = await harness.navigateByUrl('/login', LoginComponent);
    expect(loginCmp).toBeTruthy();

    const demoButtons = harness.routeNativeElement?.querySelectorAll('button.demo-chip') as NodeListOf<HTMLButtonElement>;
    demoButtons[0].click(); // HR Admin demo credentials
    harness.detectChanges();

    loginCmp.submit();

    const loginReq = httpMock.expectOne('/api/auth/login');
    expect(loginReq.request.method).toBe('POST');
    loginReq.flush({
      accessToken: 'hr-jwt-token',
      expiresAtUtc: new Date(Date.now() + 3600_000).toISOString(),
      user: {
        id: 'u-hr',
        email: 'hr@payrollpro.local',
        fullName: 'Elena Vance',
        role: 'HR',
        employeeId: null
      }
    });

    await flushMicrotasks();
    harness.detectChanges();
    await flushMicrotasks();

    expect(router.url).toBe('/employees');
    expect(harness.routeDebugElement?.componentInstance instanceof EmployeeDirectoryComponent).toBeTrue();

    // Expect directory + departments HTTP calls with Bearer token attached by authInterceptor
    const deptReq = httpMock.expectOne('/api/employees/departments');
    expect(deptReq.request.headers.get('Authorization')).toBe('Bearer hr-jwt-token');
    deptReq.flush(['Engineering', 'Finance']);

    const empReq = httpMock.expectOne('/api/employees?pageNumber=1&pageSize=8');
    expect(empReq.request.headers.get('Authorization')).toBe('Bearer hr-jwt-token');
    const pagedResult: PagedResult<Employee> = {
      items: [mayaEmployee],
      pageNumber: 1,
      pageSize: 8,
      totalCount: 1,
      totalPages: 1,
      hasPreviousPage: false,
      hasNextPage: false
    };
    empReq.flush(pagedResult);

    await flushMicrotasks();
    harness.detectChanges();
    expect(harness.routeNativeElement?.textContent).toContain('Maya Lin');
    expect(harness.routeNativeElement?.textContent).toContain('$6,200.00');

    // Navigate to Maya's payslip
    await harness.navigateByUrl('/employees/emp-maya/payslip', PayslipViewComponent);
    harness.detectChanges();
    await flushMicrotasks();

    const slipReq = httpMock.expectOne(`/api/employees/emp-maya/payslip?month=${currentYearMonth()}`);
    expect(slipReq.request.headers.get('Authorization')).toBe('Bearer hr-jwt-token');
    slipReq.flush(mayaPayslip);
    httpMock
      .expectOne(`/api/employees/emp-maya/adjustments?pageNumber=1&pageSize=50&month=${currentYearMonth()}`)
      .flush({ items: [], pageNumber: 1, pageSize: 50, totalCount: 0, totalPages: 0, hasPreviousPage: false, hasNextPage: false });

    await flushMicrotasks();
    harness.detectChanges();
    expect(harness.routeNativeElement?.textContent).toContain('$5,470.00');
    expect(harness.routeNativeElement?.textContent).toContain('Capped at $400.00');
  });

  it('Employee flow: login -> own payslip -> blocked from /employees and other employee payslips by guards', async () => {
    const harness = await RouterTestingHarness.create();
    const loginCmp = await harness.navigateByUrl('/login', LoginComponent);
    expect(loginCmp).toBeTruthy();

    const demoButtons = harness.routeNativeElement?.querySelectorAll('button.demo-chip') as NodeListOf<HTMLButtonElement>;
    demoButtons[1].click(); // Employee (Maya Lin) demo credentials
    harness.detectChanges();

    loginCmp.submit();

    const loginReq = httpMock.expectOne('/api/auth/login');
    loginReq.flush({
      accessToken: 'emp-jwt-token',
      expiresAtUtc: new Date(Date.now() + 3600_000).toISOString(),
      user: {
        id: 'u-maya',
        email: 'maya.lin@payrollpro.local',
        fullName: 'Maya Lin',
        role: 'Employee',
        employeeId: 'emp-maya'
      }
    });

    await flushMicrotasks();
    harness.detectChanges();
    await flushMicrotasks();

    expect(router.url).toBe('/employees/emp-maya/payslip');

    const ownSlipReq = httpMock.expectOne(`/api/employees/emp-maya/payslip?month=${currentYearMonth()}`);
    expect(ownSlipReq.request.headers.get('Authorization')).toBe('Bearer emp-jwt-token');
    ownSlipReq.flush(mayaPayslip);
    httpMock
      .expectOne(`/api/employees/emp-maya/adjustments?pageNumber=1&pageSize=50&month=${currentYearMonth()}`)
      .flush({ items: [], pageNumber: 1, pageSize: 50, totalCount: 0, totalPages: 0, hasPreviousPage: false, hasNextPage: false });

    await flushMicrotasks();
    harness.detectChanges();
    expect(harness.routeNativeElement?.textContent).toContain('Maya Lin');

    // Attempt unauthorized navigation to HR directory -> hrGuard redirects back to own payslip
    await harness.navigateByUrl('/employees');
    expect(router.url).toBe('/employees/emp-maya/payslip');
    expect(toastService.toasts().some((t) => t.variant === 'warning')).toBeTrue();

    // Attempt unauthorized navigation to another employee's payslip -> employeeResourceGuard blocks
    await harness.navigateByUrl('/employees/emp-other/payslip');
    expect(router.url).toBe('/employees/emp-maya/payslip');
  });
});
