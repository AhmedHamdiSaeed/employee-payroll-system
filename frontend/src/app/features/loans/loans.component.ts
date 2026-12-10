import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize, of } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { EmployeeApiService } from '../../core/services/employee-api.service';
import { EnterpriseApiService } from '../../core/services/enterprise-api.service';
import { PageHelpTopic, TourStep } from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';
import { ToastService } from '../../core/services/toast.service';
import { PageGuideBannerComponent } from '../../shared/components/page-guide-banner.component';
import { PaginationBarComponent } from '../../shared/components/pagination-bar.component';
import { currentYearMonth, positiveNumberValidator } from '../../shared/validators/employee.validators';

@Component({
  selector: 'app-loans',
  standalone: true,
  imports: [CurrencyPipe, ReactiveFormsModule, PageGuideBannerComponent, PaginationBarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page-container">
      <header class="page-header">
        <div>
          <h1>{{ i18n.t('loans.title') }}</h1>
          <p>{{ i18n.t('loans.subtitle') }}</p>
        </div>
      </header>

      <app-page-guide-banner
        pageKey="loans"
        [title]="i18n.t('loans.guideTitle')"
        [description]="i18n.t('loans.guideDesc')"
        [tourSteps]="tourSteps"
        [helpTopic]="helpTopic()" />

      @if (authService.isPayrollOperator()) {
        <section class="card panel" data-tour-id="loans-form" style="margin-bottom: 1.25rem;">
          <h2>Issue Loan / Salary Advance</h2>
          <form [formGroup]="form" (ngSubmit)="createLoan()" class="loan-grid">
            <select formControlName="employeeId">
              <option value="">Select Employee...</option>
              @for (emp of employees(); track emp.id) {
                <option [value]="emp.id">{{ emp.fullName }}</option>
              }
            </select>
            <input type="text" formControlName="title" placeholder="Title (e.g., Relocation Advance)" />
            <input type="number" step="0.01" formControlName="principalAmount" placeholder="Principal ($)" />
            <input type="number" step="0.01" formControlName="monthlyInstallment" placeholder="Monthly ($)" />
            <input type="month" formControlName="startPayPeriod" />
            <button type="submit" class="btn btn--primary btn--sm" [disabled]="busy() || form.invalid">Issue Loan</button>
          </form>
        </section>
      }

      <section class="card table-card" data-tour-id="loans-table">
        <div class="table-scroll">
          <table class="data-table">
            <thead>
              <tr>
                <th>Employee</th>
                <th>Title</th>
                <th>Start</th>
                <th class="num">Principal</th>
                <th class="num">Monthly</th>
                <th class="num">Remaining</th>
                <th>Status</th>
                @if (authService.isHr()) {
                  <th class="actions-col">Actions</th>
                }
              </tr>
            </thead>
            <tbody>
              @for (loan of loans(); track loan.id) {
                <tr>
                  <td><strong>{{ loan.employeeName }}</strong></td>
                  <td>{{ loan.title }}</td>
                  <td class="mono">{{ loan.startPayPeriod }}</td>
                  <td class="num mono">{{ loan.principalAmount | currency:'USD':'symbol':'1.2-2' }}</td>
                  <td class="num mono">{{ loan.monthlyInstallment | currency:'USD':'symbol':'1.2-2' }}</td>
                  <td class="num mono"><strong>{{ loan.remainingBalance | currency:'USD':'symbol':'1.2-2' }}</strong></td>
                  <td><span class="pill">{{ loan.status }}</span></td>
                  @if (authService.isHr()) {
                    <td class="actions-col">
                      @if (loan.status === 'Active') {
                        <button type="button" class="btn btn--danger-ghost btn--sm" (click)="cancel(loan.id)">Cancel</button>
                      }
                    </td>
                  }
                </tr>
              }
            </tbody>
          </table>
        </div>

        <app-pagination-bar
          [pageNumber]="pageNumber()"
          [pageSize]="pageSize()"
          [totalCount]="loansRes.value()?.totalCount ?? 0"
          [totalPages]="loansRes.value()?.totalPages ?? 0"
          [hasPreviousPage]="loansRes.value()?.hasPreviousPage ?? false"
          [hasNextPage]="loansRes.value()?.hasNextPage ?? false"
          [itemCount]="loans().length"
          (pageChange)="pageNumber.set($event)"
          (pageSizeChange)="pageSize.set($event); pageNumber.set(1)" />
      </section>
    </main>
  `,
  styles: [`
    .panel { padding: 1.25rem; h2 { margin: 0 0 0.9rem; font-size: 1rem; } }
    .loan-grid { display: grid; grid-template-columns: 1.3fr 1.4fr 0.8fr 0.8fr auto auto; gap: 0.6rem; align-items: center;
      select, input { padding: 0.45rem 0.65rem; border: 1px solid var(--border-strong); border-radius: var(--radius-sm); font: inherit; font-size: 0.84rem; }
    }
    .table-card { overflow: hidden; }
    .table-scroll { overflow-x: auto; }
    .data-table { width: 100%; border-collapse: collapse; text-align: start;
      th { padding: 0.8rem 1rem; font-size: 0.75rem; text-transform: uppercase; color: var(--text-muted); background: var(--bg-canvas); border-bottom: 1px solid var(--border-subtle); }
      td { padding: 0.8rem 1rem; border-bottom: 1px solid var(--border-subtle); font-size: 0.85rem; }
      .num { text-align: end; }
      .actions-col { text-align: end; }
    }
    .pill { padding: 0.15rem 0.5rem; border-radius: 9999px; background: var(--accent-soft); color: var(--accent-primary); font-size: 0.72rem; font-weight: 700; }
    @media (max-width: 960px) { .loan-grid { grid-template-columns: 1fr; } }
  `]
})
export class LoansComponent {
  private readonly enterpriseApi = inject(EnterpriseApiService);
  private readonly employeeApi = inject(EmployeeApiService);
  private readonly toast = inject(ToastService);
  readonly authService = inject(AuthService);
  readonly i18n = inject(I18nService);

  readonly busy = signal(false);
  readonly pageNumber = signal(1);
  readonly pageSize = signal(10);

  readonly employeesRes = rxResource({
    loader: () =>
      this.authService.isStaff()
        ? this.employeeApi.getEmployees({ pageNumber: 1, pageSize: 100 })
        : of({ items: [], pageNumber: 1, pageSize: 10, totalCount: 0, totalPages: 0, hasPreviousPage: false, hasNextPage: false })
  });
  readonly loansRes = rxResource({
    request: () => ({ p: this.pageNumber(), s: this.pageSize() }),
    loader: ({ request }) => this.enterpriseApi.getLoans(request.p, request.s)
  });

  readonly employees = computed(() => this.employeesRes.value()?.items ?? []);
  readonly loans = computed(() => this.loansRes.value()?.items ?? []);

  readonly form = new FormGroup({
    employeeId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    title: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    principalAmount: new FormControl(1000, { nonNullable: true, validators: [positiveNumberValidator()] }),
    monthlyInstallment: new FormControl(200, { nonNullable: true, validators: [positiveNumberValidator()] }),
    startPayPeriod: new FormControl(currentYearMonth(), { nonNullable: true, validators: [Validators.required] })
  });

  readonly tourSteps: TourStep[] = [
    {
      targetId: 'loans-form',
      titleKey: 'tour.loans.1.title',
      descriptionKey: 'tour.loans.1.desc',
      fallbackTitle: 'Issue Employee Loans & Salary Advances',
      fallbackDescription: 'Record a loan or salary advance with total amount, monthly installment, and start month.'
    },
    {
      targetId: 'loans-table',
      titleKey: 'tour.loans.2.title',
      descriptionKey: 'tour.loans.2.desc',
      fallbackTitle: 'Automatic Monthly Deductions & Balances',
      fallbackDescription: 'Track loan amount, monthly deduction, and remaining balance. Balances update automatically when the monthly payroll is finalized.'
    }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('loans.title'),
    tips: this.i18n.isRtl()
      ? [
          'عند منح سلفة جديدة، حدد الموظف والمبلغ الإجمالي والقسط الشهري وشهر بدء الاستقطاع (يجب ألا يتجاوز القسط إجمالي السلفة).',
          'بدءاً من شهر البداية المحدد، يخصم النظام القسط الشهري تلقائياً على قسيمة راتب الموظف (أو الرصيد المتبقي إذا كان أقل).',
          'عند اعتماد مسير الرواتب الشهري ينخفض الرصيد المتبقي تلقائياً، وتتحول حالة السلفة إلى مسددة بمجرد وصول الرصيد إلى صفر.',
          'يمكن للموارد البشرية إلغاء أي سلفة نشطة لإيقاف استقطاع الأقساط في الأشهر القادمة.'
        ]
      : [
          'When issuing a loan or salary advance, enter the employee, title, total amount, monthly installment (must be at most the total amount), and start month.',
          'Starting from the chosen month, each monthly payslip automatically deducts the monthly installment (or the remaining balance if smaller).',
          'When HR or Finance finalizes a monthly payroll run, remaining balances automatically decrease and loans reaching zero close as Paid Off.',
          'HR can cancel an active loan anytime to stop future monthly deductions while keeping past records visible.'
        ]
  }));

  createLoan(): void {
    if (this.form.invalid) return;
    const raw = this.form.getRawValue();
    this.busy.set(true);
    this.enterpriseApi
      .createLoan({
        employeeId: raw.employeeId,
        title: raw.title.trim(),
        principalAmount: Number(raw.principalAmount),
        monthlyInstallment: Number(raw.monthlyInstallment),
        startPayPeriod: raw.startPayPeriod
      })
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => {
          this.toast.success('Loan Issued', 'Installment schedule activated.');
          this.form.patchValue({ title: '' });
          this.loansRes.reload();
        }
      });
  }

  cancel(id: string): void {
    this.enterpriseApi.cancelLoan(id).subscribe(() => {
      this.toast.info('Loan Cancelled', 'Future deductions stopped.');
      this.loansRes.reload();
    });
  }
}
