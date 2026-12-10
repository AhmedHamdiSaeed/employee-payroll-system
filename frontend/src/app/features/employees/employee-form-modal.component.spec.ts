import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { EmployeeFormModalComponent } from './employee-form-modal.component';

describe('EmployeeFormModalComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [EmployeeFormModalComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();
  });

  it('should enforce required, email, maxLength, non-future hireDate, and positive salary validation', () => {
    const fixture = TestBed.createComponent(EmployeeFormModalComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    component.form.patchValue({
      fullName: '',
      email: 'not-an-email',
      jobTitle: 'A'.repeat(101),
      department: '',
      hireDate: '2099-01-01',
      baseMonthlySalary: 0
    });

    expect(component.form.invalid).toBeTrue();
    expect(component.form.controls.fullName.errors?.['required']).toBeTruthy();
    expect(component.form.controls.email.errors?.['email']).toBeTruthy();
    expect(component.form.controls.jobTitle.errors?.['maxlength']).toBeTruthy();
    expect(component.form.controls.department.errors?.['required']).toBeTruthy();
    expect(component.form.controls.hireDate.errors?.['futureDate']).toBeTruthy();
    expect(component.form.controls.baseMonthlySalary.errors?.['nonPositive']).toBeTruthy();
  });

  it('should be valid when all fields meet requirements including dynamic allowances', () => {
    const fixture = TestBed.createComponent(EmployeeFormModalComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();

    component.form.patchValue({
      fullName: 'Ada Lovelace',
      email: 'ada@payrollpro.local',
      jobTitle: 'Principal Engineer',
      department: 'Engineering',
      hireDate: '2025-01-15',
      baseMonthlySalary: 5500,
      status: 'Active'
    });
    component.addAllowance('Housing', 500, true);
    component.addDeduction('Health Plan', 120);

    expect(component.form.valid).toBeTrue();
    expect(component.form.controls.allowances.length).toBe(1);
    expect(component.form.controls.otherDeductions.length).toBe(1);
  });
});

