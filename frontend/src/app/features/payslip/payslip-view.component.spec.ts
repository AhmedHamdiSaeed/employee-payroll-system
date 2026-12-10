import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject } from 'rxjs';
import { problemDetailsInterceptor } from '../../core/interceptors/problem-details.interceptor';
import { Payslip } from '../../core/models/payroll.models';
import { PayslipViewComponent } from './payslip-view.component';

describe('PayslipViewComponent', () => {
  const paramMap$ = new BehaviorSubject(convertToParamMap({ id: 'emp-1' }));

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PayslipViewComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: { paramMap: paramMap$.asObservable() }
        }
      ]
    }).compileComponents();
  });

  it('should render payslip earnings, tax brackets, social insurance cap badge, and net pay', async () => {
    const httpMock = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(PayslipViewComponent);
    const component = fixture.componentInstance;
    component.selectedMonth.set('2026-03');
    fixture.detectChanges();

    const req = httpMock.expectOne('/api/employees/emp-1/payslip?month=2026-03');
    const mockPayslip: Payslip = {
      employeeId: 'emp-1',
      employeeName: 'Maya Lin',
      employeeEmail: 'maya.lin@payrollpro.local',
      jobTitle: 'Principal Engineer',
      department: 'Engineering',
      hireDate: '2023-03-15',
      payPeriod: '2026-03',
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
      generatedAtUtc: '2026-03-31T00:00:00Z'
    };

    req.flush(mockPayslip);
    httpMock
      .expectOne('/api/employees/emp-1/adjustments?pageNumber=1&pageSize=50&month=2026-03')
      .flush({ items: [], pageNumber: 1, pageSize: 50, totalCount: 0, totalPages: 0, hasPreviousPage: false, hasNextPage: false });
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Maya Lin');
    expect(text).toContain('$6,800.00');
    expect(text).toContain('$5,470.00');
    expect(text).toContain('Capped at $400.00');
    httpMock.verify();
  });

  it('should display RFC 7807 business rule error card when backend returns 422', async () => {
    const httpMock = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(PayslipViewComponent);
    const component = fixture.componentInstance;
    component.selectedMonth.set('2026-03');
    fixture.detectChanges();

    const req = httpMock.expectOne('/api/employees/emp-1/payslip?month=2026-03');
    req.flush(
      {
        status: 422,
        title: 'Business rule violation',
        detail: "Payslips cannot be generated for inactive employee 'Daniel Brooks'.",
        code: 'employee_inactive'
      },
      { status: 422, statusText: 'Unprocessable Entity' }
    );
    httpMock
      .expectOne('/api/employees/emp-1/adjustments?pageNumber=1&pageSize=50&month=2026-03')
      .flush({ items: [], pageNumber: 1, pageSize: 50, totalCount: 0, totalPages: 0, hasPreviousPage: false, hasNextPage: false });

    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('HTTP 422');
    expect(text).toContain('Business rule violation');
    expect(text).toContain('employee_inactive');
    httpMock.verify();
  });
});

