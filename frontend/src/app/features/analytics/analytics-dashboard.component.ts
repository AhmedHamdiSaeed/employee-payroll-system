import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { EnterpriseApiService } from '../../core/services/enterprise-api.service';
import { PageHelpTopic, TourStep } from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';
import { PageGuideBannerComponent } from '../../shared/components/page-guide-banner.component';
import { currentYearMonth } from '../../shared/validators/employee.validators';

@Component({
  selector: 'app-analytics-dashboard',
  standalone: true,
  imports: [CurrencyPipe, PageGuideBannerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page-container">
      <header class="page-header">
        <div>
          <h1>{{ i18n.t('analytics.title') }}</h1>
          <p>{{ i18n.t('analytics.subtitle') }}</p>
        </div>

        <label class="month-chip" data-tour-id="analytics-month">
          <span>{{ i18n.t('payslip.payPeriod') }}</span>
          <input
            type="month"
            [value]="selectedMonth()"
            (change)="onMonthChange($any($event.target).value)" />
        </label>
      </header>

      <app-page-guide-banner
        pageKey="analytics"
        [title]="i18n.t('analytics.guideTitle')"
        [description]="i18n.t('analytics.guideDesc')"
        [tourSteps]="tourSteps"
        [helpTopic]="helpTopic()" />

      @if (analyticsResource.isLoading()) {
        <section class="card loading-state">
          <span class="spinner" aria-hidden="true"></span>
          <span>{{ i18n.t('common.loading') }}</span>
        </section>
      } @else {
        @if (analytics(); as data) {
        <section class="kpi-grid" data-tour-id="analytics-kpis" aria-label="Payroll summary KPIs">
          <article class="card metric-card">
            <span>{{ i18n.t('analytics.activeHeadcount') }}</span>
            <strong class="mono">{{ data.activeEmployees }}</strong>
            <small class="muted">{{ data.inactiveEmployees }} {{ i18n.t('common.inactive') }}</small>
          </article>

          <article class="card metric-card">
            <span>{{ i18n.t('analytics.totalGross') }}</span>
            <strong class="mono">{{ data.totalGrossPayroll | currency:data.currency:'symbol':'1.2-2' }}</strong>
            <small class="muted">
              @if (data.fromFinalizedRun) { {{ i18n.t('payslip.snapshotBadge') }} } @else { Live estimate }
            </small>
          </article>

          <article class="card metric-card metric-card--accent">
            <span>{{ i18n.t('analytics.totalNet') }}</span>
            <strong class="mono">{{ data.totalNetPayroll | currency:data.currency:'symbol':'1.2-2' }}</strong>
            <small>{{ i18n.t('analytics.avgNet') }}: {{ data.averageNetSalary | currency:data.currency:'symbol':'1.2-2' }}</small>
          </article>

          <article class="card metric-card">
            <span>{{ i18n.t('analytics.taxLiability') }}</span>
            <strong class="mono">{{ data.totalIncomeTax | currency:data.currency:'symbol':'1.2-2' }}</strong>
            <small class="muted">{{ i18n.t('analytics.siLiability') }}: {{ data.totalSocialInsurance | currency:data.currency:'symbol':'1.2-2' }}</small>
          </article>
        </section>

        <section class="card dept-card" data-tour-id="analytics-depts">
          <header class="dept-card__header">
            <h2>{{ i18n.t('analytics.deptBreakdown') }}</h2>
          </header>

          <div class="table-scroll">
            <table class="data-table">
              <thead>
                <tr>
                  <th>{{ i18n.t('dir.department') }}</th>
                  <th class="num">#</th>
                  <th class="num">{{ i18n.t('payslip.gross') }}</th>
                  <th class="num">{{ i18n.t('payslip.incomeTax') }}</th>
                  <th class="num">{{ i18n.t('payslip.socialInsurance') }}</th>
                  <th class="num">{{ i18n.t('payslip.netPay') }}</th>
                  <th>Share</th>
                </tr>
              </thead>
              <tbody>
                @for (dept of data.departments; track dept.department) {
                  <tr>
                    <td><strong>{{ dept.department }}</strong></td>
                    <td class="num mono">{{ dept.employeeCount }}</td>
                    <td class="num mono">{{ dept.totalGross | currency:data.currency:'symbol':'1.2-2' }}</td>
                    <td class="num mono">{{ dept.totalTax | currency:data.currency:'symbol':'1.2-2' }}</td>
                    <td class="num mono">{{ dept.totalSocialInsurance | currency:data.currency:'symbol':'1.2-2' }}</td>
                    <td class="num mono"><strong>{{ dept.totalNet | currency:data.currency:'symbol':'1.2-2' }}</strong></td>
                    <td class="share-cell">
                      <div class="share-track">
                        <div
                          class="share-fill"
                          [style.width.%]="sharePercent(dept.totalGross, data.totalGrossPayroll)">
                        </div>
                      </div>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>
        }
      }
    </main>
  `,
  styles: [`
    .month-chip {
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
      background: var(--bg-surface);
      border: 1px solid var(--border-subtle);
      border-radius: var(--radius-sm);
      padding: 0.4rem 0.75rem;
      font-size: 0.85rem;
      font-weight: 600;
      color: var(--text-secondary);

      input {
        border: none;
        background: transparent;
        font: inherit;
        color: var(--text-primary);
      }
    }

    .kpi-grid {
      display: grid;
      grid-template-columns: repeat(4, minmax(0, 1fr));
      gap: 1rem;
      margin-bottom: 1.5rem;
    }

    .metric-card {
      padding: 1.25rem;
      display: flex;
      flex-direction: column;
      gap: 0.35rem;

      span {
        font-size: 0.8rem;
        font-weight: 600;
        color: var(--text-secondary);
      }

      strong {
        font-size: 1.45rem;
        color: var(--text-primary);
      }

      small {
        font-size: 0.78rem;
      }

      &--accent {
        background: linear-gradient(135deg, var(--accent-primary), var(--accent-secondary));
        border-color: transparent;
        color: #fff;

        span, small, strong { color: #fff; }
      }
    }

    .dept-card {
      overflow: hidden;

      &__header {
        padding: 1.125rem 1.25rem;
        border-bottom: 1px solid var(--border-subtle);

        h2 {
          margin: 0;
          font-size: 1.05rem;
        }
      }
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
    }

    .share-cell { min-width: 8rem; }

    .share-track {
      height: 0.5rem;
      background: var(--bg-muted);
      border-radius: 9999px;
      overflow: hidden;
    }

    .share-fill {
      height: 100%;
      background: var(--accent-primary);
      border-radius: 9999px;
    }

    @media (max-width: 900px) {
      .kpi-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
    }

    @media (max-width: 540px) {
      .kpi-grid { grid-template-columns: 1fr; }
    }
  `]
})
export class AnalyticsDashboardComponent {
  private readonly enterpriseApi = inject(EnterpriseApiService);
  readonly i18n = inject(I18nService);

  readonly selectedMonth = signal(currentYearMonth());

  readonly tourSteps: TourStep[] = [
    {
      targetId: 'analytics-month',
      titleKey: 'tour.analytics.1.title',
      descriptionKey: 'tour.analytics.1.desc',
      fallbackTitle: 'Select Reporting Month',
      fallbackDescription: 'Approved periods display locked official totals; open months show live estimates.'
    },
    {
      targetId: 'analytics-kpis',
      titleKey: 'tour.analytics.2.title',
      descriptionKey: 'tour.analytics.2.desc',
      fallbackTitle: 'Company Payroll Summary & Obligations',
      fallbackDescription: 'Review total gross payroll, net payouts, taxes, and social insurance.'
    },
    {
      targetId: 'analytics-depts',
      titleKey: 'tour.analytics.3.title',
      descriptionKey: 'tour.analytics.3.desc',
      fallbackTitle: 'Department Cost Comparison',
      fallbackDescription: 'See payroll cost breakdown across every department.'
    }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('analytics.title'),
    tips: this.i18n.isRtl()
      ? [
          'اختر أي شهر لمراجعة إجمالي تكلفة الرواتب وصافي الصرف والتزامات الضرائب والتأمين الاجتماعي.',
          'الأشهر المعتمدة تعرض الأرقام الرسمية المثبتة، بينما تعرض الأشهر المفتوحة التقديرات الحالية شاملة الإضافي والمكافآت.',
          'يعرض جدول الأقسام وأشرطة التوزيع حصة كل قسم من إجمالي ميزانية الرواتب الشهرية.',
          'يتم استبعاد الموظفين غير النشطين أو الذين تم تعيينهم بعد الشهر المختار تلقائياً من حسابات الشهر.'
        ]
      : [
          'Pick any month to review total payroll cost, net disbursement, income tax, and social insurance obligations.',
          'Months with an approved payroll run display locked official figures, whereas open months show current live estimates.',
          'Department breakdown rows and share bars compare payroll spending across every team.',
          'Inactive employees and future hires are automatically excluded from the selected month’s figures.'
        ]
  }));

  readonly analyticsResource = rxResource({
    request: () => this.selectedMonth(),
    loader: ({ request }) => this.enterpriseApi.getAnalytics(request)
  });

  readonly analytics = computed(() => this.analyticsResource.value());

  onMonthChange(month: string): void {
    if (month) {
      this.selectedMonth.set(month);
    }
  }

  sharePercent(deptGross: number, totalGross: number): number {
    if (!totalGross || totalGross <= 0) return 0;
    return Math.min(100, Math.round((deptGross / totalGross) * 100));
  }
}

