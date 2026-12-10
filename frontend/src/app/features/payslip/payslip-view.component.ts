import { CurrencyPipe, DatePipe, PercentPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal
} from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { EMPTY, finalize, map } from 'rxjs';
import { AdjustmentType } from '../../core/models/enterprise.models';
import { ApiProblemError } from '../../core/models/problem-details.models';
import { AuthService } from '../../core/services/auth.service';
import { EmployeeApiService } from '../../core/services/employee-api.service';
import { EnterpriseApiService } from '../../core/services/enterprise-api.service';
import { PageHelpTopic, TourStep } from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';
import { ToastService } from '../../core/services/toast.service';
import { PageGuideBannerComponent } from '../../shared/components/page-guide-banner.component';
import { currentYearMonth, positiveNumberValidator } from '../../shared/validators/employee.validators';

@Component({
  selector: 'app-payslip-view',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, PercentPipe, RouterLink, ReactiveFormsModule, PageGuideBannerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './payslip-view.component.html',
  styleUrl: './payslip-view.component.scss'
})
export class PayslipViewComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly employeeApi = inject(EmployeeApiService);
  private readonly enterpriseApi = inject(EnterpriseApiService);
  private readonly toast = inject(ToastService);
  readonly authService = inject(AuthService);
  readonly i18n = inject(I18nService);

  readonly employeeId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('id') ?? '')),
    { initialValue: '' }
  );

  readonly selectedMonth = signal(currentYearMonth());
  readonly adjBusy = signal(false);

  readonly adjForm = new FormGroup({
    type: new FormControl<AdjustmentType>('Overtime', { nonNullable: true }),
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(150)]
    }),
    amount: new FormControl<number>(150, {
      nonNullable: true,
      validators: [Validators.required, positiveNumberValidator()]
    })
  });

  readonly tourSteps: TourStep[] = [
    {
      targetId: 'slip-period-picker',
      titleKey: 'payslip.payPeriod',
      descriptionKey: 'payslip.guideDesc',
      fallbackTitle: 'Select Pay Period',
      fallbackDescription: 'Pick any month to calculate a live payslip or view a locked approved statement.'
    },
    {
      targetId: 'slip-kpi',
      titleKey: 'payslip.netPay',
      descriptionKey: 'payslip.gross',
      fallbackTitle: 'Compensation Summary',
      fallbackDescription: 'Compare Gross Salary, Total Deductions, and final Net Take-Home Pay.'
    },
    {
      targetId: 'slip-tax-tiers',
      titleKey: 'payslip.taxSchedule',
      descriptionKey: 'payslip.taxableIncome',
      fallbackTitle: 'Tax Bracket Breakdown',
      fallbackDescription: 'See clearly how taxable earnings are calculated across each tax bracket.'
    }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('payslip.title'),
    tips: this.i18n.isRtl()
      ? [
          'الموظفون المعينون خلال الشهر يُحتسب راتبهم الأساسي بنسبة عدد الأيام الفعلية.',
          'عند اعتماد مسير الرواتب الشهري تصبح القسيمة مثبتة ولا تتأثر بأي تعديل لاحق.',
          'يمكن لمدير الموارد البشرية إضافة عمل إضافي أو مكافآت أو خصم إجازة دون راتب لكل شهر.'
        ]
      : [
          'Mid-month hires are automatically calculated proportionally based on calendar days worked in their first month.',
          'Once a monthly Payroll Run is approved, its payslip figures stay locked against later rate changes.',
          'HR can add monthly Overtime, Bonuses, or Unpaid Leave items below before the month is locked.'
        ]
  }));

  readonly payslipResource = rxResource({
    request: () => {
      const id = this.employeeId();
      const month = this.selectedMonth();
      return id && month ? { id, month } : undefined;
    },
    loader: ({ request }) =>
      request ? this.employeeApi.getPayslip(request.id, request.month) : EMPTY
  });

  readonly adjustmentsResource = rxResource({
    request: () => {
      const id = this.employeeId();
      const month = this.selectedMonth();
      return id && month ? { id, month } : undefined;
    },
    loader: ({ request }) =>
      request ? this.enterpriseApi.getAdjustments(request.id, request.month) : EMPTY
  });

  readonly payslip = computed(() => this.payslipResource.value());
  readonly adjustments = computed(() => this.adjustmentsResource.value() ?? []);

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

  addAdjustment(): void {
    if (this.adjForm.invalid || !this.employeeId()) {
      this.adjForm.markAllAsTouched();
      return;
    }

    const raw = this.adjForm.getRawValue();
    this.adjBusy.set(true);
    this.enterpriseApi
      .createAdjustment({
        employeeId: this.employeeId(),
        payPeriod: this.selectedMonth(),
        type: raw.type,
        description: raw.description.trim(),
        amount: Number(raw.amount)
      })
      .pipe(finalize(() => this.adjBusy.set(false)))
      .subscribe({
        next: () => {
          this.toast.success('Adjustment Added', `${raw.type} recorded for ${this.selectedMonth()}.`);
          this.adjForm.reset({ type: 'Overtime', description: '', amount: 150 });
          this.adjustmentsResource.reload();
          this.payslipResource.reload();
        }
      });
  }

  deleteAdjustment(id: string): void {
    this.adjBusy.set(true);
    this.enterpriseApi
      .deleteAdjustment(id)
      .pipe(finalize(() => this.adjBusy.set(false)))
      .subscribe({
        next: () => {
          this.toast.info('Adjustment Removed', 'Period adjustment deleted.');
          this.adjustmentsResource.reload();
          this.payslipResource.reload();
        }
      });
  }

  printPayslip(): void {
    window.print();
  }
}
