import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { of } from 'rxjs';
import { EosbCalculation, TerminationReason } from '../../core/models/enterprise.models';
import { AuthService } from '../../core/services/auth.service';
import { EmployeeApiService } from '../../core/services/employee-api.service';
import { EnterpriseApiService } from '../../core/services/enterprise-api.service';
import { PageHelpTopic, TourStep } from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';
import { ToastService } from '../../core/services/toast.service';
import { PageGuideBannerComponent } from '../../shared/components/page-guide-banner.component';
import { PaginationBarComponent } from '../../shared/components/pagination-bar.component';
import { todayIsoDate } from '../../shared/validators/employee.validators';

@Component({
  selector: 'app-assets-documents',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, ReactiveFormsModule, PageGuideBannerComponent, PaginationBarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page-container">
      <header class="page-header">
        <div>
          <h1>{{ i18n.t('assets.title') }}</h1>
          <p>{{ i18n.t('assets.subtitle') }}</p>
        </div>
      </header>

      <app-page-guide-banner
        pageKey="assets"
        [title]="i18n.t('assets.guideTitle')"
        [description]="i18n.t('assets.guideDesc')"
        [tourSteps]="tourSteps"
        [helpTopic]="helpTopic()" />

      <div class="grid-2">
        <section class="card panel" data-tour-id="assets-panel">
          <h2>Company Assets</h2>
          @if (authService.isHr()) {
            <form [formGroup]="assetForm" (ngSubmit)="addAsset()" class="inline-form">
              <input type="text" formControlName="assetTag" placeholder="Tag (LAP-003)" />
              <input type="text" formControlName="name" placeholder="Asset Name" />
              <input type="text" formControlName="category" placeholder="Category" />
              <button type="submit" class="btn btn--primary btn--sm" [disabled]="assetForm.invalid">Add</button>
            </form>
          }

          <table class="data-table">
            <thead>
              <tr>
                <th>Tag</th>
                <th>Asset</th>
                <th>Assigned To</th>
                <th>Status</th>
                @if (authService.isHr()) { <th class="actions-col">Actions</th> }
              </tr>
            </thead>
            <tbody>
              @for (a of assets(); track a.id) {
                <tr>
                  <td class="mono"><strong>{{ a.assetTag }}</strong></td>
                  <td>{{ a.name }}</td>
                  <td>{{ a.assignedEmployeeName ?? '—' }}</td>
                  <td>{{ a.status }}</td>
                  @if (authService.isHr()) {
                    <td class="actions-col">
                      @if (a.status === 'Assigned') {
                        <button type="button" class="btn btn--ghost btn--sm" (click)="returnAsset(a.id)">Return</button>
                      } @else if (employees().length > 0) {
                        <select (change)="assignAsset(a.id, $any($event.target).value)">
                          <option value="">Assign...</option>
                          @for (emp of employees(); track emp.id) {
                            <option [value]="emp.id">{{ emp.fullName }}</option>
                          }
                        </select>
                      }
                    </td>
                  }
                </tr>
              }
            </tbody>
          </table>

          <app-pagination-bar
            [pageNumber]="assetsPage()"
            [pageSize]="assetsSize()"
            [totalCount]="assetsRes.value()?.totalCount ?? 0"
            [totalPages]="assetsRes.value()?.totalPages ?? 0"
            [hasPreviousPage]="assetsRes.value()?.hasPreviousPage ?? false"
            [hasNextPage]="assetsRes.value()?.hasNextPage ?? false"
            [itemCount]="assets().length"
            (pageChange)="assetsPage.set($event)"
            (pageSizeChange)="assetsSize.set($event); assetsPage.set(1)" />
        </section>

        <section class="card panel" data-tour-id="eosb-panel">
          <h2>End-of-Service (EOSB / Gratuity) Calculator</h2>
          <form [formGroup]="eosbForm" (ngSubmit)="calculateEosb()" class="inline-form">
            @if (authService.isStaff()) {
              <select formControlName="employeeId">
                <option value="">Select Employee...</option>
                @for (emp of employees(); track emp.id) {
                  <option [value]="emp.id">{{ emp.fullName }}</option>
                }
              </select>
            }
            <input type="date" formControlName="terminationDate" />
            <select formControlName="reason">
              <option value="Resignation">Resignation</option>
              <option value="Termination">Termination</option>
            </select>
            <button type="submit" class="btn btn--primary btn--sm" [disabled]="eosbForm.invalid">Calculate</button>
          </form>

          @if (eosbResult(); as res) {
            <div class="eosb-card">
              <p><strong>{{ res.employeeName }}</strong> &bull; {{ res.yearsOfService }} yrs ({{ res.reason }})</p>
              <p>First 5y: {{ res.firstFiveYearsAmount | currency:res.currency:'symbol':'1.2-2' }} | Beyond 5y: {{ res.subsequentYearsAmount | currency:res.currency:'symbol':'1.2-2' }} | Multiplier: {{ res.entitlementMultiplier }}</p>
              <p class="eosb-total">Total Gratuity: <strong class="mono">{{ res.totalGratuityAmount | currency:res.currency:'symbol':'1.2-2' }}</strong></p>
            </div>
          }
        </section>
      </div>

      <section class="card panel" style="margin-top: 1.25rem;" data-tour-id="notif-panel">
        <h2>Notifications Outbox (Finalized / Paid Payslips)</h2>
        @if (notifications().length === 0) {
          <p class="muted">No notifications queued yet. Finalize or mark a Payroll Run Paid to generate payslip notices.</p>
        } @else {
          <table class="data-table">
            <thead>
              <tr>
                <th>Sent</th>
                <th>Recipient</th>
                <th>Subject</th>
                <th>Preview</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              @for (n of notifications(); track n.id) {
                <tr>
                  <td>{{ n.createdAtUtc | date:'short' }}</td>
                  <td>{{ n.recipientEmail }}</td>
                  <td><strong>{{ n.subject }}</strong></td>
                  <td>{{ n.bodyPreview }}</td>
                  <td>{{ n.status }}</td>
                </tr>
              }
            </tbody>
          </table>

          <app-pagination-bar
            [pageNumber]="notifPage()"
            [pageSize]="notifSize()"
            [totalCount]="notifRes.value()?.totalCount ?? 0"
            [totalPages]="notifRes.value()?.totalPages ?? 0"
            [hasPreviousPage]="notifRes.value()?.hasPreviousPage ?? false"
            [hasNextPage]="notifRes.value()?.hasNextPage ?? false"
            [itemCount]="notifications().length"
            (pageChange)="notifPage.set($event)"
            (pageSizeChange)="notifSize.set($event); notifPage.set(1)" />
        }
      </section>
    </main>
  `,
  styles: [`
    .grid-2 { display: grid; grid-template-columns: 1.25fr 1fr; gap: 1.25rem; align-items: start; }
    .panel { padding: 1.25rem; h2 { margin: 0 0 0.9rem; font-size: 1rem; } }
    .inline-form { display: flex; flex-wrap: wrap; gap: 0.5rem; margin-bottom: 1rem;
      input, select { flex: 1; min-width: 7rem; padding: 0.42rem 0.6rem; border: 1px solid var(--border-strong); border-radius: var(--radius-sm); font-size: 0.84rem; }
    }
    .data-table { width: 100%; border-collapse: collapse; text-align: start;
      th { padding: 0.65rem 0.75rem; font-size: 0.72rem; text-transform: uppercase; color: var(--text-muted); background: var(--bg-canvas); border-bottom: 1px solid var(--border-subtle); }
      td { padding: 0.65rem 0.75rem; border-bottom: 1px solid var(--border-subtle); font-size: 0.84rem; }
      .actions-col { text-align: end; }
    }
    .eosb-card { padding: 0.9rem; border-radius: var(--radius-md); background: var(--bg-canvas); border: 1px solid var(--border-subtle); p { margin: 0.25rem 0; font-size: 0.85rem; } }
    .eosb-total { font-size: 1rem !important; color: var(--accent-primary); margin-top: 0.5rem !important; }
    @media (max-width: 920px) { .grid-2 { grid-template-columns: 1fr; } }
  `]
})
export class AssetsDocumentsComponent {
  private readonly enterpriseApi = inject(EnterpriseApiService);
  private readonly employeeApi = inject(EmployeeApiService);
  private readonly toast = inject(ToastService);
  readonly authService = inject(AuthService);
  readonly i18n = inject(I18nService);

  readonly eosbResult = signal<EosbCalculation | null>(null);
  readonly assetsPage = signal(1);
  readonly assetsSize = signal(10);
  readonly notifPage = signal(1);
  readonly notifSize = signal(10);

  readonly employeesRes = rxResource({
    loader: () =>
      this.authService.isStaff()
        ? this.employeeApi.getEmployees({ pageNumber: 1, pageSize: 100 })
        : of({ items: [], pageNumber: 1, pageSize: 10, totalCount: 0, totalPages: 0, hasPreviousPage: false, hasNextPage: false })
  });
  readonly assetsRes = rxResource({
    request: () => ({ p: this.assetsPage(), s: this.assetsSize() }),
    loader: ({ request }) => this.enterpriseApi.getAssets(request.p, request.s)
  });
  readonly notifRes = rxResource({
    request: () => ({ p: this.notifPage(), s: this.notifSize() }),
    loader: ({ request }) => this.enterpriseApi.getNotifications(request.p, request.s)
  });

  readonly employees = computed(() => this.employeesRes.value()?.items ?? []);
  readonly assets = computed(() => this.assetsRes.value()?.items ?? []);
  readonly notifications = computed(() => this.notifRes.value()?.items ?? []);

  readonly assetForm = new FormGroup({
    assetTag: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    category: new FormControl('Laptop', { nonNullable: true, validators: [Validators.required] })
  });

  readonly eosbForm = new FormGroup({
    employeeId: new FormControl(this.authService.employeeId() ?? '', { nonNullable: true }),
    terminationDate: new FormControl(todayIsoDate(), { nonNullable: true, validators: [Validators.required] }),
    reason: new FormControl<TerminationReason>('Resignation', { nonNullable: true })
  });

  readonly tourSteps: TourStep[] = [
    { targetId: 'assets-panel', titleKey: 'tour.assets.1.title', descriptionKey: 'tour.assets.1.desc', fallbackTitle: 'Track Company Equipment & Employee Documents', fallbackDescription: 'Assign company devices to staff and automatically return them to inventory when an employee leaves.' },
    { targetId: 'eosb-panel', titleKey: 'tour.assets.2.title', descriptionKey: 'tour.assets.2.desc', fallbackTitle: 'End-of-Service Gratuity Calculator', fallbackDescription: 'Calculate end-of-service benefits based on years of service and separation reason.' },
    { targetId: 'notif-panel', titleKey: 'tour.assets.3.title', descriptionKey: 'tour.assets.3.desc', fallbackTitle: 'Employee Pay Notification History', fallbackDescription: 'View salary disbursement and import completion notifications.' }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('assets.title'),
    tips: this.i18n.isRtl()
      ? [
          'سلّم أجهزة الشركة (الحواسيب والهواتف والشاشات) للموظفين أو أعدها إلى المخزون المتاح بنقرة واحدة.',
          'عند أرشفة ملف أي موظف في الدليل تعود أصوله المسلمة تلقائياً إلى حالة متاح لتسليمها لموظف آخر.',
          'استخدم قسم مكافأة نهاية الخدمة لحساب مستحقات انتهاء الخدمة بدقة: نصف راتب سنوياً لأول 5 سنوات وراتب كامل لما بعدها، مع نسب الاستقالة القانونية أو 100% عند إنهاء الخدمة.',
          'تابع في الجدول السفلي جميع إشعارات صرف الرواتب وإتمام الاستيراد الجماعي المرسلة للموظفين.'
        ]
      : [
          'Register company laptops, phones, and monitors, assign them to employees, or mark them returned or under maintenance.',
          'Archiving an employee automatically releases all their assigned company equipment back to Available inventory.',
          'Use the End-of-Service Calculator to compute severance: 0.5 month salary per year for years 1–5 and 1.0 month per year beyond 5 years (with statutory resignation tiers or 100% for termination).',
          'Check the Notifications log below to review salary payment alerts and import completion notices.'
        ]
  }));

  addAsset(): void {
    if (this.assetForm.invalid) return;
    this.enterpriseApi.createAsset(this.assetForm.getRawValue()).subscribe(() => {
      this.toast.success('Asset Registered', 'Added to inventory.');
      this.assetForm.reset({ category: 'Laptop' });
      this.assetsRes.reload();
    });
  }

  assignAsset(assetId: string, employeeId: string): void {
    if (!employeeId) return;
    this.enterpriseApi.assignAsset(assetId, employeeId).subscribe(() => {
      this.toast.success('Asset Assigned', 'Assigned to employee.');
      this.assetsRes.reload();
    });
  }

  returnAsset(assetId: string): void {
    this.enterpriseApi.returnAsset(assetId).subscribe(() => {
      this.toast.info('Asset Returned', 'Marked Available.');
      this.assetsRes.reload();
    });
  }

  calculateEosb(): void {
    const raw = this.eosbForm.getRawValue();
    const empId = raw.employeeId || this.authService.employeeId() || '';
    if (!empId) return;
    this.enterpriseApi.calculateEosb(empId, raw.terminationDate, raw.reason).subscribe((res) => {
      this.eosbResult.set(res);
    });
  }
}
