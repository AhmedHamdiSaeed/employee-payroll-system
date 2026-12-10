import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { EMPTY, finalize } from 'rxjs';
import { PayrollRunDetail } from '../../core/models/enterprise.models';
import { AuthService } from '../../core/services/auth.service';
import { EnterpriseApiService } from '../../core/services/enterprise-api.service';
import { PageHelpTopic, TourStep } from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';
import { ToastService } from '../../core/services/toast.service';
import { PageGuideBannerComponent } from '../../shared/components/page-guide-banner.component';
import { PaginationBarComponent } from '../../shared/components/pagination-bar.component';
import { currentYearMonth } from '../../shared/validators/employee.validators';

@Component({
  selector: 'app-payroll-runs',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink, PageGuideBannerComponent, PaginationBarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page-container">
      <header class="page-header no-print">
        <div>
          <h1>{{ i18n.t('runs.title') }}</h1>
          <p>{{ i18n.t('runs.subtitle') }}</p>
        </div>

        <div class="run-creator" data-tour-id="runs-create">
          <input
            type="month"
            [value]="payPeriod()"
            (change)="payPeriod.set($any($event.target).value)"
            aria-label="Pay period" />
          <button
            type="button"
            class="btn btn--primary"
            [disabled]="busy()"
            (click)="generateDraft()">
            {{ i18n.t('runs.generateDraft') }}
          </button>
        </div>
      </header>

      <app-page-guide-banner
        pageKey="payroll-runs"
        [title]="i18n.t('runs.guideTitle')"
        [description]="i18n.t('runs.guideDesc')"
        [tourSteps]="tourSteps"
        [helpTopic]="helpTopic()" />

      <section class="card table-card no-print" data-tour-id="runs-list">
        @if (runsResource.isLoading()) {
          <div class="loading-state">
            <span class="spinner" aria-hidden="true"></span>
            <span>{{ i18n.t('common.loading') }}</span>
          </div>
        } @else if (runs().length === 0) {
          <div class="empty-state">
            <h2>No payroll runs yet</h2>
            <p>Select a month above and prepare your first Draft run.</p>
          </div>
        } @else {
          <div class="table-scroll">
            <table class="data-table">
              <thead>
                <tr>
                  <th>{{ i18n.t('payslip.payPeriod') }}</th>
                  <th>{{ i18n.t('dir.status') }}</th>
                  <th class="num">#</th>
                  <th class="num">{{ i18n.t('payslip.gross') }}</th>
                  <th class="num">{{ i18n.t('payslip.incomeTax') }}</th>
                  <th class="num">{{ i18n.t('payslip.netPay') }}</th>
                  <th>Created</th>
                  <th class="actions-col">{{ i18n.t('dir.colActions') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (run of runs(); track run.id) {
                  <tr>
                    <td><strong class="mono">{{ run.payPeriod }}</strong></td>
                    <td>
                      <span class="run-pill" [class]="'run-pill run-pill--' + run.status.toLowerCase()">
                        {{ run.status }}
                      </span>
                    </td>
                    <td class="num mono">{{ run.employeeCount }}</td>
                    <td class="num mono">{{ run.totalGross | currency:'USD':'symbol':'1.2-2' }}</td>
                    <td class="num mono">{{ run.totalIncomeTax | currency:'USD':'symbol':'1.2-2' }}</td>
                    <td class="num mono"><strong>{{ run.totalNet | currency:'USD':'symbol':'1.2-2' }}</strong></td>
                    <td>{{ run.createdAtUtc | date:'MMM d, y' }}</td>
                    <td class="actions-col">
                      <div class="row-actions">
                        <button type="button" class="btn btn--ghost btn--sm" (click)="selectRun(run.id)">
                          Details
                        </button>
                        @if (run.status === 'Draft' && (authService.isPayrollOperator() || authService.isPayrollApprover())) {
                          <button
                            type="button"
                            class="btn btn--ghost btn--sm"
                            [disabled]="busy()"
                            (click)="reviewRun(run.id)">
                            {{ i18n.t('runs.review') }}
                          </button>
                        }
                        @if ((run.status === 'Draft' || run.status === 'Reviewed') && authService.isPayrollApprover()) {
                          <button
                            type="button"
                            class="btn btn--accent-outline btn--sm"
                            [disabled]="busy()"
                            (click)="finalizeRun(run.id)">
                            {{ i18n.t('runs.finalize') }}
                          </button>
                        }
                        @if (run.status === 'Finalized' && authService.isPayrollApprover()) {
                          <button
                            type="button"
                            class="btn btn--primary btn--sm"
                            [disabled]="busy()"
                            (click)="markPaid(run.id)">
                            {{ i18n.t('runs.markPaid') }}
                          </button>
                        }
                        <button
                          type="button"
                          class="btn btn--ghost btn--sm"
                          (click)="downloadCsv(run.id)">
                          {{ i18n.t('runs.exportCsv') }}
                        </button>
                        <button
                          type="button"
                          class="btn btn--ghost btn--sm"
                          (click)="downloadWps(run.id)">
                          {{ i18n.t('runs.exportWps') }}
                        </button>
                      </div>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <app-pagination-bar
            [pageNumber]="runsPage()"
            [pageSize]="runsSize()"
            [totalCount]="runsResource.value()?.totalCount ?? 0"
            [totalPages]="runsResource.value()?.totalPages ?? 0"
            [hasPreviousPage]="runsResource.value()?.hasPreviousPage ?? false"
            [hasNextPage]="runsResource.value()?.hasNextPage ?? false"
            [itemCount]="runs().length"
            (pageChange)="runsPage.set($event)"
            (pageSizeChange)="runsSize.set($event); runsPage.set(1)" />
        }
      </section>

      @if (selectedRun(); as detail) {
        <section class="card detail-card" data-tour-id="runs-snapshots">
          <header class="detail-card__header no-print">
            <div>
              <h2>{{ detail.payPeriod }} &mdash; {{ detail.status }}</h2>
              <p class="muted">{{ detail.employeeCount }} payslips &bull; Net {{ detail.totalNet | currency:'USD':'symbol':'1.2-2' }}</p>
            </div>
            <div class="row-actions">
              <button type="button" class="btn btn--ghost btn--sm" (click)="downloadCsv(detail.id)">
                {{ i18n.t('runs.exportCsv') }}
              </button>
              <button type="button" class="btn btn--primary btn--sm" (click)="printBatch()">
                {{ i18n.t('runs.printBatch') }}
              </button>
            </div>
          </header>

          <div class="table-scroll no-print">
            <table class="data-table">
              <thead>
                <tr>
                  <th>{{ i18n.t('dir.colEmployee') }}</th>
                  <th>{{ i18n.t('dir.department') }}</th>
                  <th class="num">{{ i18n.t('payslip.gross') }}</th>
                  <th class="num">{{ i18n.t('payslip.incomeTax') }}</th>
                  <th class="num">{{ i18n.t('payslip.socialInsurance') }}</th>
                  <th class="num">{{ i18n.t('payslip.netPay') }}</th>
                  <th class="actions-col">{{ i18n.t('dir.payslip') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (s of snapshots(); track s.id) {
                  <tr>
                    <td>
                      <strong>{{ s.employeeName }}</strong>
                      @if (s.isProrated) {
                        <span class="mini-tag">Prorated</span>
                      }
                    </td>
                    <td>{{ s.department }}</td>
                    <td class="num mono">{{ s.grossSalary | currency:'USD':'symbol':'1.2-2' }}</td>
                    <td class="num mono">{{ s.incomeTax | currency:'USD':'symbol':'1.2-2' }}</td>
                    <td class="num mono">{{ s.socialInsurance | currency:'USD':'symbol':'1.2-2' }}</td>
                    <td class="num mono"><strong>{{ s.netSalary | currency:'USD':'symbol':'1.2-2' }}</strong></td>
                    <td class="actions-col">
                      <a [routerLink]="['/employees', s.employeeId, 'payslip']" class="btn btn--ghost btn--sm">
                        View
                      </a>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <app-pagination-bar
            class="no-print"
            [pageNumber]="snapPage()"
            [pageSize]="snapSize()"
            [totalCount]="snapshotsResource.value()?.totalCount ?? detail.employeeCount"
            [totalPages]="snapshotsResource.value()?.totalPages ?? 0"
            [hasPreviousPage]="snapshotsResource.value()?.hasPreviousPage ?? false"
            [hasNextPage]="snapshotsResource.value()?.hasNextPage ?? false"
            [itemCount]="snapshots().length"
            (pageChange)="snapPage.set($event)"
            (pageSizeChange)="snapSize.set($event); snapPage.set(1)" />

          <!-- Printable batch pay stubs -->
          <div class="print-only">
            @for (s of detail.snapshots; track s.id) {
              <article class="print-stub">
                <h2>{{ s.employeeName }} ({{ s.department }} &bull; {{ s.jobTitle }})</h2>
                <p>Pay Period: {{ detail.payPeriod }} | Status: {{ detail.status }}</p>
                <p>
                  Gross: {{ s.grossSalary | currency:'USD':'symbol':'1.2-2' }} |
                  Tax: {{ s.incomeTax | currency:'USD':'symbol':'1.2-2' }} |
                  Insurance: {{ s.socialInsurance | currency:'USD':'symbol':'1.2-2' }} |
                  Other Deductions: {{ s.totalOtherDeductions | currency:'USD':'symbol':'1.2-2' }} |
                  <strong>Net Pay: {{ s.netSalary | currency:'USD':'symbol':'1.2-2' }}</strong>
                </p>
              </article>
            }
          </div>
        </section>
      }
    </main>
  `,
  styles: [`
    .run-creator {
      display: flex;
      align-items: center;
      gap: 0.65rem;
      flex-wrap: wrap;

      input[type="month"] {
        padding: 0.5rem 0.7rem;
        border: 1px solid var(--border-strong);
        border-radius: var(--radius-sm);
        font: inherit;
        background: var(--bg-surface);
      }
    }

    .table-card, .detail-card {
      overflow: hidden;
      margin-bottom: 1.5rem;
    }

    .detail-card__header {
      padding: 1.125rem 1.25rem;
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 1rem;
      border-bottom: 1px solid var(--border-subtle);

      h2 { margin: 0; font-size: 1.1rem; }
      p { margin: 0.2rem 0 0; font-size: 0.82rem; }
    }

    .table-scroll { overflow-x: auto; }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      text-align: start;

      th {
        padding: 0.85rem 1rem;
        font-size: 0.75rem;
        text-transform: uppercase;
        color: var(--text-muted);
        background: var(--bg-canvas);
        border-bottom: 1px solid var(--border-subtle);
      }

      td {
        padding: 0.85rem 1rem;
        border-bottom: 1px solid var(--border-subtle);
        font-size: 0.875rem;
      }

      .num { text-align: end; }
      .actions-col { text-align: end; white-space: nowrap; }
    }

    .row-actions {
      display: inline-flex;
      gap: 0.4rem;
      align-items: center;
    }

    .run-pill {
      padding: 0.2rem 0.55rem;
      border-radius: 9999px;
      font-size: 0.72rem;
      font-weight: 700;

      &--draft { background: #fef3c7; color: #92400e; }
      &--reviewed { background: #e0e7ff; color: #3730a3; }
      &--finalized { background: #dbeafe; color: #1e40af; }
      &--paid { background: #dcfce7; color: #166534; }
    }

    .mini-tag {
      margin-inline-start: 0.4rem;
      padding: 0.1rem 0.4rem;
      border-radius: 9999px;
      font-size: 0.7rem;
      background: var(--bg-muted);
    }

    .print-only { display: none; }

    @media print {
      .no-print { display: none !important; }
      .print-only { display: block; }
      .print-stub {
        padding: 1.25rem;
        border: 1px solid #cbd5e1;
        margin-bottom: 1rem;
        page-break-after: always;
      }
    }
  `]
})
export class PayrollRunsComponent {
  private readonly enterpriseApi = inject(EnterpriseApiService);
  private readonly toast = inject(ToastService);
  readonly authService = inject(AuthService);
  readonly i18n = inject(I18nService);

  readonly payPeriod = signal(currentYearMonth());
  readonly busy = signal(false);
  readonly selectedRun = signal<PayrollRunDetail | null>(null);
  readonly runsPage = signal(1);
  readonly runsSize = signal(10);
  readonly snapPage = signal(1);
  readonly snapSize = signal(15);

  readonly tourSteps: TourStep[] = [
    {
      targetId: 'runs-create',
      titleKey: 'tour.runs.1.title',
      descriptionKey: 'tour.runs.1.desc',
      fallbackTitle: 'Step 1: Prepare or Refresh Monthly Draft',
      fallbackDescription: 'Choose a pay month and calculate a draft payroll for all eligible active employees.'
    },
    {
      targetId: 'runs-list',
      titleKey: 'tour.runs.2.title',
      descriptionKey: 'tour.runs.2.desc',
      fallbackTitle: 'Step 2: Review, Approve, Export & Confirm Payment',
      fallbackDescription: 'Review totals, lock approved payslips, mark as paid after transfer, or export bank sheets.'
    }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('runs.title'),
    tips: this.i18n.isRtl()
      ? [
          'أنشئ مسودة المسير لأي شهر لإدراج جميع الموظفين النشطين المؤهلين مع احتساب البدلات والساعات الإضافية وأقساط السلف.',
          'طالما أن الحالة «مسودة»، يمكنك إعادة الاحتساب في أي وقت عند تعديل الرواتب أو الموافقة على إجازات دون راتب.',
          'خطوات الاعتماد بالترتيب: «اعتماد المراجعة» للتحقق، ثم «اعتماد المسير» لتثبيت القسائم وخصم أقساط السلف تلقائياً، ثم «تأكيد الصرف» عند التحويل.',
          'بعد اعتماد المسير يمكنك تنزيل ملف التحويل البنكي للرواتب أو طباعة جميع القسائم دفعة واحدة بصيغة PDF.'
        ]
      : [
          'Prepare a monthly Draft to calculate salaries for all eligible active employees, automatically including mid-month proration, monthly adjustments, unpaid leave deductions, and active loan installments.',
          'While a payroll run is in Draft, you can refresh and recalculate anytime before review.',
          'Follow the workflow steps: click Mark Reviewed for verification, then Finalize to lock payslips and automatically decrement active loan balances, and finally Mark Paid after salary transfer.',
          'Once finalized, download the bank transfer spreadsheet or WPS file, print all payslips together as PDF, and notify employees automatically.'
        ]
  }));

  readonly runsResource = rxResource({
    request: () => ({ p: this.runsPage(), s: this.runsSize() }),
    loader: ({ request }) => this.enterpriseApi.getPayrollRuns(request.p, request.s)
  });

  readonly snapshotsResource = rxResource({
    request: () => {
      const run = this.selectedRun();
      return run ? { id: run.id, p: this.snapPage(), s: this.snapSize() } : undefined;
    },
    loader: ({ request }) =>
      request
        ? this.enterpriseApi.getPayrollRunSnapshots(request.id, request.p, request.s)
        : EMPTY
  });

  readonly runs = computed(() => this.runsResource.value()?.items ?? []);
  readonly snapshots = computed(() => this.snapshotsResource.value()?.items ?? this.selectedRun()?.snapshots ?? []);

  generateDraft(): void {
    const period = this.payPeriod();
    if (!period) return;
    this.busy.set(true);
    this.enterpriseApi
      .createOrRecalculateDraftRun(period)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (detail) => {
          this.toast.success('Draft Ready', `Payroll draft prepared for ${detail.payPeriod}.`);
          this.selectedRun.set(detail);
          this.runsResource.reload();
        }
      });
  }

  selectRun(id: string): void {
    this.snapPage.set(1);
    this.enterpriseApi.getPayrollRunById(id).subscribe((detail) => {
      this.selectedRun.set(detail);
    });
  }

  reviewRun(id: string): void {
    this.busy.set(true);
    this.enterpriseApi
      .reviewRun(id)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (detail) => {
          this.toast.info('Run Reviewed', `${detail.payPeriod} is ready for finance finalization.`);
          this.selectedRun.set(detail);
          this.runsResource.reload();
        }
      });
  }

  finalizeRun(id: string): void {
    this.busy.set(true);
    this.enterpriseApi
      .finalizeRun(id)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (detail) => {
          this.toast.success('Payroll Approved', `${detail.payPeriod} payroll is now approved and locked.`);
          this.selectedRun.set(detail);
          this.runsResource.reload();
        }
      });
  }

  markPaid(id: string): void {
    this.busy.set(true);
    this.enterpriseApi
      .markRunPaid(id)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (detail) => {
          this.toast.success('Marked as Paid', `${detail.payPeriod} marked Paid.`);
          this.selectedRun.set(detail);
          this.runsResource.reload();
        }
      });
  }

  downloadCsv(id: string): void {
    this.enterpriseApi.exportRunCsv(id).subscribe((blob) => {
      this.saveBlob(blob, `payroll-run-${id}.csv`);
    });
  }

  downloadWps(id: string): void {
    this.enterpriseApi.exportRunWps(id).subscribe((blob) => {
      this.saveBlob(blob, `wps-disbursement-${id}.sif.csv`);
    });
  }

  private saveBlob(blob: Blob, filename: string): void {
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    a.click();
    URL.revokeObjectURL(url);
  }

  printBatch(): void {
    window.print();
  }
}

