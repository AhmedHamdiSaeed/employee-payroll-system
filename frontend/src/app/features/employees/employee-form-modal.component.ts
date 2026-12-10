import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal
} from '@angular/core';
import {
  FormArray,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { finalize } from 'rxjs';
import {
  Employee,
  EmployeeStatus,
  SaveEmployeePayload
} from '../../core/models/employee.models';
import { ApiProblemError } from '../../core/models/problem-details.models';
import { EmployeeApiService } from '../../core/services/employee-api.service';
import { I18nService } from '../../core/services/i18n.service';
import { ToastService } from '../../core/services/toast.service';
import {
  nonFutureDateValidator,
  positiveNumberValidator,
  todayIsoDate
} from '../../shared/validators/employee.validators';

type AllowanceFormGroup = FormGroup<{
  name: FormControl<string>;
  amount: FormControl<number>;
  isTaxable: FormControl<boolean>;
}>;

type DeductionFormGroup = FormGroup<{
  name: FormControl<string>;
  amount: FormControl<number>;
}>;

@Component({
  selector: 'app-employee-form-modal',
  standalone: true,
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './employee-form-modal.component.html',
  styleUrl: './employee-form-modal.component.scss'
})
export class EmployeeFormModalComponent {
  private readonly employeeApi = inject(EmployeeApiService);
  private readonly toast = inject(ToastService);
  readonly i18n = inject(I18nService);

  readonly employee = input<Employee | null>(null);
  readonly saved = output<Employee>();
  readonly closed = output<void>();

  readonly saving = signal(false);
  readonly serverErrors = signal<string[]>([]);
  readonly maxHireDate = todayIsoDate();
  readonly isEditMode = computed(() => this.employee() !== null);

  readonly form = new FormGroup({
    fullName: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(100)]
    }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(256), Validators.email]
    }),
    jobTitle: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(100)]
    }),
    department: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(100)]
    }),
    hireDate: new FormControl(todayIsoDate(), {
      nonNullable: true,
      validators: [Validators.required, nonFutureDateValidator()]
    }),
    baseMonthlySalary: new FormControl<number>(3000, {
      nonNullable: true,
      validators: [Validators.required, positiveNumberValidator()]
    }),
    status: new FormControl<EmployeeStatus>('Active', {
      nonNullable: true,
      validators: [Validators.required]
    }),
    createLoginAccount: new FormControl<boolean>(false, { nonNullable: true }),
    initialPassword: new FormControl<string>('', { nonNullable: true }),
    bankName: new FormControl<string>('', { nonNullable: true }),
    iban: new FormControl<string>('', { nonNullable: true }),
    allowances: new FormArray<AllowanceFormGroup>([]),
    otherDeductions: new FormArray<DeductionFormGroup>([])
  });

  constructor() {
    effect(() => {
      const current = this.employee();
      this.serverErrors.set([]);
      this.form.controls.allowances.clear();
      this.form.controls.otherDeductions.clear();

      if (current) {
        this.form.patchValue({
          fullName: current.fullName,
          email: current.email,
          jobTitle: current.jobTitle,
          department: current.department,
          hireDate: current.hireDate,
          baseMonthlySalary: current.baseMonthlySalary,
          status: current.status,
          createLoginAccount: false,
          initialPassword: '',
          bankName: current.bankName ?? '',
          iban: current.iban ?? ''
        });

        for (const allowance of current.allowances) {
          this.addAllowance(allowance.name, allowance.amount, allowance.isTaxable);
        }
        for (const deduction of current.otherDeductions) {
          this.addDeduction(deduction.name, deduction.amount);
        }
      } else {
        this.form.reset({
          fullName: '',
          email: '',
          jobTitle: '',
          department: '',
          hireDate: todayIsoDate(),
          baseMonthlySalary: 3000,
          status: 'Active',
          createLoginAccount: false,
          initialPassword: '',
          bankName: '',
          iban: ''
        });
      }
    });
  }

  onProvisionLoginToggle(enabled: boolean): void {
    const pw = this.form.controls.initialPassword;
    if (enabled) {
      pw.setValidators([Validators.required, Validators.minLength(8)]);
    } else {
      pw.clearValidators();
      pw.setValue('');
    }
    pw.updateValueAndValidity();
  }

  addAllowance(name = '', amount = 250, isTaxable = true): void {
    this.form.controls.allowances.push(
      new FormGroup({
        name: new FormControl(name, {
          nonNullable: true,
          validators: [Validators.required, Validators.maxLength(100)]
        }),
        amount: new FormControl<number>(amount, {
          nonNullable: true,
          validators: [Validators.required, positiveNumberValidator()]
        }),
        isTaxable: new FormControl<boolean>(isTaxable, { nonNullable: true })
      })
    );
  }

  removeAllowance(index: number): void {
    this.form.controls.allowances.removeAt(index);
  }

  addDeduction(name = '', amount = 50): void {
    this.form.controls.otherDeductions.push(
      new FormGroup({
        name: new FormControl(name, {
          nonNullable: true,
          validators: [Validators.required, Validators.maxLength(100)]
        }),
        amount: new FormControl<number>(amount, {
          nonNullable: true,
          validators: [Validators.required, positiveNumberValidator()]
        })
      })
    );
  }

  removeDeduction(index: number): void {
    this.form.controls.otherDeductions.removeAt(index);
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.serverErrors.set([]);

    const raw = this.form.getRawValue();
    const existing = this.employee();
    const payload: SaveEmployeePayload = {
      fullName: raw.fullName.trim(),
      email: raw.email.trim(),
      jobTitle: raw.jobTitle.trim(),
      department: raw.department.trim(),
      hireDate: raw.hireDate,
      baseMonthlySalary: Number(raw.baseMonthlySalary),
      status: raw.status,
      allowances: raw.allowances.map((a) => ({
        name: a.name.trim(),
        amount: Number(a.amount),
        isTaxable: a.isTaxable
      })),
      otherDeductions: raw.otherDeductions.map((d) => ({
        name: d.name.trim(),
        amount: Number(d.amount)
      })),
      createLoginAccount: !existing && raw.createLoginAccount,
      initialPassword: !existing && raw.createLoginAccount ? raw.initialPassword : null,
      bankName: raw.bankName.trim() || null,
      iban: raw.iban.trim() || null
    };

    const request$ = existing
      ? this.employeeApi.updateEmployee(existing.id, payload)
      : this.employeeApi.createEmployee(payload);

    request$
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (savedEmployee) => {
          this.toast.success(
            existing ? 'Employee Updated' : 'Employee Created',
            `${savedEmployee.fullName} has been saved.`
          );
          this.saved.emit(savedEmployee);
        },
        error: (err: unknown) => {
          if (err instanceof ApiProblemError) {
            const messages = Object.values(err.fieldErrors).flat();
            this.serverErrors.set(messages.length > 0 ? messages : [err.detail]);
          } else {
            this.serverErrors.set(['Failed to save employee record.']);
          }
        }
      });
  }
}
