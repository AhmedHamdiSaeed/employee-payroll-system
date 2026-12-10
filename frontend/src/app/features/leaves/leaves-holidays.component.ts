import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize, of } from 'rxjs';
import { LeaveType } from '../../core/models/enterprise.models';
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
  selector: 'app-leaves-holidays',
  standalone: true,
  imports: [DatePipe, ReactiveFormsModule, PageGuideBannerComponent, PaginationBarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page-container">
      <header class="page-header">
        <div>
          <h1>{{ i18n.t('leaves.title') }}</h1>
          <p>{{ i18n.t('leaves.subtitle') }}</p>
        </div>
      </header>

      <app-page-guide-banner
        pageKey="leaves"
        [title]="i18n.t('leaves.guideTitle')"
        [description]="i18n.t('leaves.guideDesc')"
        [tourSteps]="tourSteps"
        [helpTopic]="helpTopic()" />

      <div class="two-col">
        <section class="card panel" data-tour-id="leaves-submit">
          <h2>{{ i18n.t('leaves.requestsTitle') }}</h2>

          <form [formGroup]="leaveForm" (ngSubmit)="submitLeave()" class="stack-form">
            @if (authService.isHr() || authService.isLeaveApprover()) {
              <div class="field">
                <label>Employee</label>
                <select formControlName="employeeId">
                  <option value="">Select employee...</option>
                  @for (emp of employees(); track emp.id) {
                    <option [value]="emp.id">{{ emp.fullName }}</option>
                  }
                </select>
              </div>
            }

            <div class="grid-3">
              <div class="field">
                <label>Leave Type</label>
                <select formControlName="leaveType">
                  <option value="Annual">Annual</option>
                  <option value="Sick">Sick</option>
                  <option value="Unpaid">Unpaid (Auto-Deducts)</option>
                </select>
              </div>
              <div class="field">
                <label>Start Date</label>
                <input type="date" formControlName="startDate" />
              </div>
              <div class="field">
                <label>End Date</label>
                <input type="date" formControlName="endDate" />
              </div>
            </div>

            <div class="field">
              <label>Reason</label>
              <input type="text" formControlName="reason" maxlength="300" placeholder="Reason for leave" />
            </div>

            <button type="submit" class="btn btn--primary btn--sm" [disabled]="busy() || leaveForm.invalid">
              Submit Request
            </button>
          </form>

          <div class="table-scroll" style="margin-top: 1.25rem;">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Employee</th>
                  <th>Type</th>
                  <th>Dates</th>
                  <th class="num">Days</th>
                  <th>Status</th>
                  @if (authService.isLeaveApprover()) {
                    <th class="actions-col">Actions</th>
                  }
                </tr>
              </thead>
              <tbody>
                @for (l of leaves(); track l.id) {
                  <tr>
                    <td><strong>{{ l.employeeName }}</strong></td>
                    <td>{{ l.leaveType }}</td>
                    <td>{{ l.startDate }} &rarr; {{ l.endDate }}</td>
                    <td class="num mono">{{ l.daysCount }}</td>
                    <td><span class="pill" [class]="'pill pill--' + l.status.toLowerCase()">{{ l.status }}</span></td>
                    @if (authService.isLeaveApprover()) {
                      <td class="actions-col">
                        @if (l.status === 'Pending') {
                          <div class="row-actions">
                            <button type="button" class="btn btn--primary btn--sm" (click)="approve(l.id)">Approve</button>
                            <button type="button" class="btn btn--danger-ghost btn--sm" (click)="reject(l.id)">Reject</button>
                          </div>
                        }
                      </td>
                    }
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <app-pagination-bar
            [pageNumber]="leavesPage()"
            [pageSize]="leavesSize()"
            [totalCount]="leavesResource.value()?.totalCount ?? 0"
            [totalPages]="leavesResource.value()?.totalPages ?? 0"
            [hasPreviousPage]="leavesResource.value()?.hasPreviousPage ?? false"
            [hasNextPage]="leavesResource.value()?.hasNextPage ?? false"
            [itemCount]="leaves().length"
            (pageChange)="leavesPage.set($event)"
            (pageSizeChange)="leavesSize.set($event); leavesPage.set(1)" />
        </section>

        <section class="card panel" data-tour-id="leaves-holidays">
          <h2>{{ i18n.t('leaves.holidaysTitle') }}</h2>

          @if (authService.isHr()) {
            <form [formGroup]="holidayForm" (ngSubmit)="addHoliday()" class="stack-form" style="margin-bottom: 1rem;">
              <div class="grid-2">
                <input type="text" formControlName="name" placeholder="Holiday name" />
                <input type="date" formControlName="date" />
              </div>
              <button type="submit" class="btn btn--ghost btn--sm" [disabled]="busy() || holidayForm.invalid">
                + Add Holiday
              </button>
            </form>
          }

          <ul class="holiday-list">
            @for (h of holidays(); track h.id) {
              <li>
                <div>
                  <strong>{{ h.name }}</strong>
                  <small class="muted">{{ h.date | date:'mediumDate' }}</small>
                </div>
                @if (authService.isHr()) {
                  <button type="button" class="btn-icon btn-icon--danger" (click)="deleteHoliday(h.id)">&times;</button>
                }
              </li>
            }
          </ul>

          <app-pagination-bar
            [pageNumber]="holidaysPage()"
            [pageSize]="holidaysSize()"
            [totalCount]="holidaysResource.value()?.totalCount ?? 0"
            [totalPages]="holidaysResource.value()?.totalPages ?? 0"
            [hasPreviousPage]="holidaysResource.value()?.hasPreviousPage ?? false"
            [hasNextPage]="holidaysResource.value()?.hasNextPage ?? false"
            [itemCount]="holidays().length"
            [showPageSize]="false"
            (pageChange)="holidaysPage.set($event)" />
        </section>
      </div>
    </main>
  `,
  styles: [`
    .two-col { display: grid; grid-template-columns: 1.6fr 1fr; gap: 1.25rem; align-items: start; }
    .panel { padding: 1.25rem; h2 { margin: 0 0 1rem; font-size: 1.05rem; } }
    .stack-form { display: flex; flex-direction: column; gap: 0.75rem; }
    .grid-3 { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 0.65rem; }
    .grid-2 { display: grid; grid-template-columns: 1.4fr 1fr; gap: 0.65rem; input { padding: 0.45rem 0.65rem; border: 1px solid var(--border-strong); border-radius: var(--radius-sm); } }
    .table-scroll { overflow-x: auto; }
    .data-table {
      width: 100%; border-collapse: collapse; text-align: start;
      th { padding: 0.65rem 0.75rem; font-size: 0.72rem; text-transform: uppercase; color: var(--text-muted); background: var(--bg-canvas); border-bottom: 1px solid var(--border-subtle); }
      td { padding: 0.65rem 0.75rem; border-bottom: 1px solid var(--border-subtle); font-size: 0.84rem; }
      .num { text-align: end; }
      .actions-col { text-align: end; }
    }
    .row-actions { display: inline-flex; gap: 0.35rem; }
    .pill { padding: 0.15rem 0.5rem; border-radius: 9999px; font-size: 0.72rem; font-weight: 700;
      &--pending { background: #fef3c7; color: #92400e; }
      &--approved { background: #dcfce7; color: #166534; }
      &--rejected { background: #fee2e2; color: #991b1b; }
    }
    .holiday-list { list-style: none; margin: 0; padding: 0; display: flex; flex-direction: column; gap: 0.6rem;
      li { display: flex; justify-content: space-between; align-items: center; padding: 0.6rem 0.75rem; border: 1px solid var(--border-subtle); border-radius: var(--radius-sm);
        strong { display: block; font-size: 0.875rem; }
        small { font-size: 0.78rem; }
      }
    }
    @media (max-width: 900px) { .two-col, .grid-3, .grid-2 { grid-template-columns: 1fr; } }
  `]
})
export class LeavesHolidaysComponent {
  private readonly enterpriseApi = inject(EnterpriseApiService);
  private readonly employeeApi = inject(EmployeeApiService);
  private readonly toast = inject(ToastService);
  readonly authService = inject(AuthService);
  readonly i18n = inject(I18nService);

  readonly busy = signal(false);
  readonly leavesPage = signal(1);
  readonly leavesSize = signal(10);
  readonly holidaysPage = signal(1);
  readonly holidaysSize = signal(10);

  readonly employeesResource = rxResource({
    loader: () =>
      this.authService.isStaff()
        ? this.employeeApi.getEmployees({ pageNumber: 1, pageSize: 100 })
        : of({ items: [], pageNumber: 1, pageSize: 10, totalCount: 0, totalPages: 0, hasPreviousPage: false, hasNextPage: false })
  });

  readonly leavesResource = rxResource({
    request: () => ({ p: this.leavesPage(), s: this.leavesSize() }),
    loader: ({ request }) => this.enterpriseApi.getLeaves(request.p, request.s)
  });
  readonly holidaysResource = rxResource({
    request: () => ({ p: this.holidaysPage(), s: this.holidaysSize() }),
    loader: ({ request }) => this.enterpriseApi.getHolidays(request.p, request.s)
  });

  readonly employees = computed(() => this.employeesResource.value()?.items ?? []);
  readonly leaves = computed(() => this.leavesResource.value()?.items ?? []);
  readonly holidays = computed(() => this.holidaysResource.value()?.items ?? []);

  readonly leaveForm = new FormGroup({
    employeeId: new FormControl(this.authService.employeeId() ?? '', { nonNullable: true }),
    leaveType: new FormControl<LeaveType>('Annual', { nonNullable: true }),
    startDate: new FormControl(todayIsoDate(), { nonNullable: true, validators: [Validators.required] }),
    endDate: new FormControl(todayIsoDate(), { nonNullable: true, validators: [Validators.required] }),
    reason: new FormControl('', { nonNullable: true, validators: [Validators.required] })
  });

  readonly holidayForm = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    date: new FormControl(todayIsoDate(), { nonNullable: true, validators: [Validators.required] })
  });

  readonly tourSteps: TourStep[] = [
    {
      targetId: 'leaves-submit',
      titleKey: 'tour.leaves.1.title',
      descriptionKey: 'tour.leaves.1.desc',
      fallbackTitle: 'Submit & Review Leave Requests',
      fallbackDescription: 'Submit Annual, Sick, or Unpaid leave. Approving Unpaid leave automatically deducts the unpaid days from that month’s payroll.'
    },
    {
      targetId: 'leaves-holidays',
      titleKey: 'tour.leaves.2.title',
      descriptionKey: 'tour.leaves.2.desc',
      fallbackTitle: 'Official Company Public Holidays',
      fallbackDescription: 'View and manage official company public holidays.'
    }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('leaves.title'),
    tips: this.i18n.isRtl()
      ? [
          'يمكن للموظف تقديم طلب إجازة سنوية أو مرضية أو دون راتب مع تحديد تاريخ البداية والنهاية والسبب.',
          'عند اعتماد إجازة دون راتب، يضيف النظام تلقائياً خصماً شهرياً بقيمة (الراتب الأساسي ÷ 30) × عدد أيام الإجازة.',
          'تتم مراجعة الطلبات والموافقة عليها أو رفضها من قِبل مدير القسم أو إدارة الموارد البشرية فقط.',
          'يعرض تقويم العطلات الرسمية الأيام المعتمدة للشركة (مثل رأس السنة والأعياد الوطنية) بشكل دائم.'
        ]
      : [
          'Employees can submit Annual, Sick, or Unpaid leave requests for themselves, while HR can submit requests on behalf of any staff member.',
          'Approving an Unpaid leave request automatically creates a monthly payroll deduction equal to (Base Salary ÷ 30) × number of leave days.',
          'Pending requests can only be approved or declined by a Department Manager or HR.',
          'Use the Public Holidays section to keep recurring and fixed company holidays visible to everyone.'
        ]
  }));

  submitLeave(): void {
    const raw = this.leaveForm.getRawValue();
    const empId = raw.employeeId || this.authService.employeeId() || '';
    if (!empId || this.leaveForm.invalid) return;

    this.busy.set(true);
    this.enterpriseApi
      .submitLeave({
        employeeId: empId,
        leaveType: raw.leaveType,
        startDate: raw.startDate,
        endDate: raw.endDate,
        reason: raw.reason.trim()
      })
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: () => {
          this.toast.success('Leave Submitted', 'Leave request sent for review.');
          this.leaveForm.patchValue({ reason: '' });
          this.leavesResource.reload();
        }
      });
  }

  approve(id: string): void {
    this.enterpriseApi.approveLeave(id).subscribe(() => {
      this.toast.success('Approved', 'Leave request approved.');
      this.leavesResource.reload();
    });
  }

  reject(id: string): void {
    this.enterpriseApi.rejectLeave(id).subscribe(() => {
      this.toast.info('Rejected', 'Leave request rejected.');
      this.leavesResource.reload();
    });
  }

  addHoliday(): void {
    if (this.holidayForm.invalid) return;
    const raw = this.holidayForm.getRawValue();
    this.enterpriseApi
      .createHoliday({ name: raw.name.trim(), date: raw.date, isRecurring: true })
      .subscribe(() => {
        this.holidayForm.patchValue({ name: '' });
        this.holidaysResource.reload();
      });
  }

  deleteHoliday(id: string): void {
    this.enterpriseApi.deleteHoliday(id).subscribe(() => this.holidaysResource.reload());
  }
}
