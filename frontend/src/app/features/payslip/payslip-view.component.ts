import { CurrencyPipe, DatePipe, PercentPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal
} from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { EMPTY, map } from 'rxjs';
import { ApiProblemError } from '../../core/models/problem-details.models';
import { AuthService } from '../../core/services/auth.service';
import { EmployeeApiService } from '../../core/services/employee-api.service';
import { currentYearMonth } from '../../shared/validators/employee.validators';

@Component({
  selector: 'app-payslip-view',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, PercentPipe, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './payslip-view.component.html',
  styleUrl: './payslip-view.component.scss'
})
export class PayslipViewComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly employeeApi = inject(EmployeeApiService);
  readonly authService = inject(AuthService);

  readonly employeeId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('id') ?? '')),
    { initialValue: '' }
  );

  readonly selectedMonth = signal(currentYearMonth());

  readonly payslipResource = rxResource({
    request: () => {
      const id = this.employeeId();
      const month = this.selectedMonth();
      return id && month ? { id, month } : undefined;
    },
    loader: ({ request }) =>
      request ? this.employeeApi.getPayslip(request.id, request.month) : EMPTY
  });

  readonly payslip = computed(() => this.payslipResource.value());

  readonly errorDetails = computed(() => {
    const err = this.payslipResource.error();
    if (!err) {
      return null;
    }
    if (err instanceof ApiProblemError) {
      return {
        status: err.status,
        title: err.title,
        detail: err.detail,
        code: err.code
      };
    }
    return {
      status: 500,
      title: 'Unable to calculate payslip',
      detail: 'An unexpected error occurred while generating this payslip.',
      code: undefined
    };
  });

  readonly composition = computed(() => {
    const p = this.payslip();
    if (!p || p.grossSalary <= 0) {
      return null;
    }
    const pct = (val: number) => Math.max(0, Math.min(100, (val / p.grossSalary) * 100));
    return {
      netPct: pct(p.netSalary),
      taxPct: pct(p.incomeTax),
      insurancePct: pct(p.socialInsurance),
      otherPct: pct(p.totalOtherDeductions)
    };
  });

  onMonthChange(value: string): void {
    if (value) {
      this.selectedMonth.set(value);
    }
  }

  printPayslip(): void {
    window.print();
  }
}

