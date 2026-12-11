import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal
} from '@angular/core';
import { rxResource, takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  Subject,
  catchError,
  combineLatest,
  debounceTime,
  distinctUntilChanged,
  finalize,
  map,
  of,
  switchMap,
  tap
} from 'rxjs';
import { Employee, EmployeeQuery, EmployeeStatus, PagedResult } from '../../core/models/employee.models';

export function normalizeSearchQuery(raw: string): string {
  return raw.trim().replace(/\s+/g, ' ');
}
import { EmployeeApiService } from '../../core/services/employee-api.service';
import { PageHelpTopic, TourStep } from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';
import { ToastService } from '../../core/services/toast.service';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog.component';
import { PageGuideBannerComponent } from '../../shared/components/page-guide-banner.component';
import { PaginationBarComponent } from '../../shared/components/pagination-bar.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { EmployeeFormModalComponent } from './employee-form-modal.component';

@Component({
  selector: 'app-employee-directory',
  standalone: true,
  imports: [
    CurrencyPipe,
    DatePipe,
    RouterLink,
    StatusBadgeComponent,
    EmployeeFormModalComponent,
    ConfirmDialogComponent,
    PageGuideBannerComponent,
    PaginationBarComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './employee-directory.component.html',
  styleUrl: './employee-directory.component.scss'
})
export class EmployeeDirectoryComponent {
  private readonly employeeApi = inject(EmployeeApiService);
  private readonly toast = inject(ToastService);
  readonly i18n = inject(I18nService);

  private readonly searchInput$ = new Subject<string>();
  private readonly reload$ = new BehaviorSubject<number>(0);

  readonly searchInput = signal('');
  readonly searchTerm = signal('');
  readonly department = signal('');
  readonly status = signal<EmployeeStatus | ''>('');
  readonly pageNumber = signal(1);
  readonly pageSize = signal(8);
  readonly pagedData = signal<PagedResult<Employee> | undefined>(undefined);
  readonly loading = signal(true);
  readonly loadError = signal<unknown>(null);

  readonly modalOpen = signal(false);
  readonly editingEmployee = signal<Employee | null>(null);
  readonly deletingEmployee = signal<Employee | null>(null);
  readonly deletingBusy = signal(false);

  readonly tourSteps: TourStep[] = [
    {
      targetId: 'dir-add-btn',
      titleKey: 'tour.dir.1.title',
      descriptionKey: 'tour.dir.1.desc',
      fallbackTitle: 'Add a New Employee & Login Access',
      fallbackDescription: 'Create employee profiles with base salary, allowances, deductions, and optional portal login credentials.'
    },
    {
      targetId: 'dir-filters',
      titleKey: 'tour.dir.2.title',
      descriptionKey: 'tour.dir.2.desc',
      fallbackTitle: 'Search & Filter Your Team',
      fallbackDescription: 'Filter employees by name, email, department, or Active/Inactive status.'
    },
    {
      targetId: 'dir-table',
      titleKey: 'tour.dir.3.title',
      descriptionKey: 'tour.dir.3.desc',
      fallbackTitle: 'Review Compensation Packages',
      fallbackDescription: 'Inspect base monthly salaries, fixed allowances, hire dates, and employment status.'
    },
    {
      targetId: 'dir-row-actions',
      titleKey: 'tour.dir.4.title',
      descriptionKey: 'tour.dir.4.desc',
      fallbackTitle: 'View Payslips, Edit, or Archive',
      fallbackDescription: 'Open an employee monthly payslip, edit their compensation, or archive inactive records.'
    }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('dir.helpTitle'),
    tips: this.i18n.isRtl()
      ? [
          'استخدم شريط البحث والتصفية للوصول السريع إلى الموظفين حسب الاسم أو البريد أو القسم أو الحالة.',
          'عند إضافة موظف جديد، تُميّز الحقول الإلزامية بنجمة (*) مع إمكانية إضافة البدلات الخاضعة أو المعفاة من الضريبة والبيانات البنكية.',
          'تفعيل خيار إنشاء حساب دخول ذاتي يمنح الموظف صلاحية الاطلاع على قسائم راتبه وتقديم طلبات الإجازة بنفسه فقط.',
          'أرشفة الموظف تجعل حالته غير نشط وتُرجع عُهد الشركة المسلمة له إلى متاح تلقائياً مع حفظ سجل رواتبه السابقة.'
        ]
      : [
          'Search and filter by name, email, job title, department, or Active/Inactive status at any time.',
          'When adding an employee, required fields are marked with an asterisk (*), and you can enter allowances, fixed deductions, and bank details.',
          'Enabling self-service portal login gives the employee secure access to view only their own payslips and submit leave requests.',
          'Archiving an employee marks them Inactive, automatically returns any assigned company equipment to Available, and keeps their historical payslips intact.'
        ]
  }));

  readonly departmentsResource = rxResource({
    loader: () => this.employeeApi.getDepartments()
  });

  readonly employeesResource = {
    isLoading: () => this.loading(),
    error: () => this.loadError(),
    reload: () => this.reload$.next(this.reload$.value + 1)
  };

  readonly departments = computed(() => this.departmentsResource.value() ?? []);
  readonly employees = computed(() => this.pagedData()?.items ?? []);
  readonly totalCount = computed(() => this.pagedData()?.totalCount ?? 0);
  readonly totalPages = computed(() => this.pagedData()?.totalPages ?? 0);

  constructor() {
    // 1. Debounce (350ms), normalize spaces, and deduplicate consecutive queries
    this.searchInput$
      .pipe(
        debounceTime(350),
        map((raw) => normalizeSearchQuery(raw)),
        distinctUntilChanged(),
        takeUntilDestroyed()
      )
      .subscribe((normalized) => {
        if (normalized !== this.searchTerm()) {
          this.pageNumber.set(1);
          this.searchTerm.set(normalized);
        }
      });

    // 2. React to query/filter/pagination changes with switchMap so stale in-flight HTTP requests abort cleanly
    combineLatest([
      toObservable(this.searchTerm),
      toObservable(this.department),
      toObservable(this.status),
      toObservable(this.pageNumber),
      toObservable(this.pageSize),
      this.reload$
    ])
      .pipe(
        map(
          ([searchTerm, department, status, pageNumber, pageSize, reload]): { query: EmployeeQuery; reload: number } => ({
            query: {
              pageNumber,
              pageSize,
              searchTerm: normalizeSearchQuery(searchTerm),
              department,
              status
            },
            reload
          })
        ),
        distinctUntilChanged(
          (a, b) =>
            a.reload === b.reload &&
            a.query.pageNumber === b.query.pageNumber &&
            a.query.pageSize === b.query.pageSize &&
            a.query.searchTerm === b.query.searchTerm &&
            a.query.department === b.query.department &&
            a.query.status === b.query.status
        ),
        tap(() => {
          this.loading.set(true);
          this.loadError.set(null);
        }),
        switchMap(({ query }) =>
          this.employeeApi.getEmployees(query).pipe(
            catchError((err) => {
              this.loadError.set(err);
              return of(undefined);
            })
          )
        ),
        takeUntilDestroyed()
      )
      .subscribe((result) => {
        this.loading.set(false);
        if (result !== undefined) {
          this.pagedData.set(result);
        }
      });
  }

  onSearchInput(value: string): void {
    this.searchInput.set(value);
    this.searchInput$.next(value);
  }

  onDepartmentChange(value: string): void {
    this.department.set(value);
    this.pageNumber.set(1);
  }

  onStatusChange(value: string): void {
    this.status.set(value as EmployeeStatus | '');
    this.pageNumber.set(1);
  }

  onPageSizeChange(value: string): void {
    this.pageSize.set(Number(value));
    this.pageNumber.set(1);
  }

  clearFilters(): void {
    this.searchInput.set('');
    this.searchTerm.set('');
    this.department.set('');
    this.status.set('');
    this.pageNumber.set(1);
  }

  goToPage(page: number): void {
    if (page >= 1 && page <= this.totalPages()) {
      this.pageNumber.set(page);
    }
  }

  openCreateModal(): void {
    this.editingEmployee.set(null);
    this.modalOpen.set(true);
  }

  openEditModal(employee: Employee): void {
    this.editingEmployee.set(employee);
    this.modalOpen.set(true);
  }

  closeModal(): void {
    this.modalOpen.set(false);
    this.editingEmployee.set(null);
  }

  onEmployeeSaved(): void {
    this.closeModal();
    this.employeesResource.reload();
    this.departmentsResource.reload();
  }

  promptDelete(employee: Employee): void {
    this.deletingEmployee.set(employee);
  }

  cancelDelete(): void {
    this.deletingEmployee.set(null);
  }

  confirmDelete(): void {
    const target = this.deletingEmployee();
    if (!target) {
      return;
    }

    this.deletingBusy.set(true);
    this.employeeApi
      .deleteEmployee(target.id)
      .pipe(finalize(() => this.deletingBusy.set(false)))
      .subscribe({
        next: () => {
          this.toast.success('Employee Archived', `${target.fullName} has been deactivated and archived.`);
          this.deletingEmployee.set(null);
          this.employeesResource.reload();
          this.departmentsResource.reload();
        }
      });
  }

  sumAllowances(employee: Employee): number {
    return employee.allowances.reduce((sum, a) => sum + a.amount, 0);
  }
}
