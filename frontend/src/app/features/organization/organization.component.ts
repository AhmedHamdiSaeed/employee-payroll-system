import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { EnterpriseApiService } from '../../core/services/enterprise-api.service';
import { PageHelpTopic, TourStep } from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';
import { ToastService } from '../../core/services/toast.service';
import { PageGuideBannerComponent } from '../../shared/components/page-guide-banner.component';
import { PaginationBarComponent } from '../../shared/components/pagination-bar.component';

@Component({
  selector: 'app-organization',
  standalone: true,
  imports: [ReactiveFormsModule, PageGuideBannerComponent, PaginationBarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page-container">
      <header class="page-header">
        <div>
          <h1>{{ i18n.t('org.title') }}</h1>
          <p>{{ i18n.t('org.subtitle') }}</p>
        </div>
      </header>

      <app-page-guide-banner
        pageKey="organization"
        [title]="i18n.t('org.guideTitle')"
        [description]="i18n.t('org.guideDesc')"
        [tourSteps]="tourSteps"
        [helpTopic]="helpTopic()" />

      <div class="org-grid" data-tour-id="org-masters">
        <section class="card panel">
          <h2>Branches</h2>
          <form [formGroup]="branchForm" (ngSubmit)="addBranch()" class="inline-form">
            <input type="text" formControlName="code" placeholder="Code" />
            <input type="text" formControlName="name" placeholder="Name" />
            <input type="text" formControlName="city" placeholder="City" />
            <input type="text" formControlName="country" placeholder="Country" />
            <button type="submit" class="btn btn--primary btn--sm" [disabled]="branchForm.invalid">Add</button>
          </form>
          <ul class="item-list">
            @for (b of branches(); track b.id) {
              <li>
                <span><strong>{{ b.code }}</strong> &bull; {{ b.name }} ({{ b.city }}, {{ b.country }})</span>
                <button type="button" class="btn-icon btn-icon--danger" (click)="delBranch(b.id)">&times;</button>
              </li>
            }
          </ul>
          <app-pagination-bar
            [pageNumber]="branchesPage()"
            [pageSize]="branchesSize()"
            [totalCount]="branchesRes.value()?.totalCount ?? 0"
            [totalPages]="branchesRes.value()?.totalPages ?? 0"
            [hasPreviousPage]="branchesRes.value()?.hasPreviousPage ?? false"
            [hasNextPage]="branchesRes.value()?.hasNextPage ?? false"
            [itemCount]="branches().length"
            [showPageSize]="false"
            (pageChange)="branchesPage.set($event)" />
        </section>

        <section class="card panel">
          <h2>Departments</h2>
          <form [formGroup]="deptForm" (ngSubmit)="addDept()" class="inline-form">
            <input type="text" formControlName="code" placeholder="Code" />
            <input type="text" formControlName="name" placeholder="Name" />
            <input type="text" formControlName="costCenter" placeholder="Cost Center" />
            <button type="submit" class="btn btn--primary btn--sm" [disabled]="deptForm.invalid">Add</button>
          </form>
          <ul class="item-list">
            @for (d of departments(); track d.id) {
              <li>
                <span><strong>{{ d.code }}</strong> &bull; {{ d.name }} ({{ d.costCenter }})</span>
                <button type="button" class="btn-icon btn-icon--danger" (click)="delDept(d.id)">&times;</button>
              </li>
            }
          </ul>
          <app-pagination-bar
            [pageNumber]="deptsPage()"
            [pageSize]="deptsSize()"
            [totalCount]="deptsRes.value()?.totalCount ?? 0"
            [totalPages]="deptsRes.value()?.totalPages ?? 0"
            [hasPreviousPage]="deptsRes.value()?.hasPreviousPage ?? false"
            [hasNextPage]="deptsRes.value()?.hasNextPage ?? false"
            [itemCount]="departments().length"
            [showPageSize]="false"
            (pageChange)="deptsPage.set($event)" />
        </section>

        <section class="card panel">
          <h2>Job Titles</h2>
          <form [formGroup]="jobForm" (ngSubmit)="addJob()" class="inline-form">
            <input type="text" formControlName="code" placeholder="Code" />
            <input type="text" formControlName="title" placeholder="Title" />
            <button type="submit" class="btn btn--primary btn--sm" [disabled]="jobForm.invalid">Add</button>
          </form>
          <ul class="item-list">
            @for (j of jobs(); track j.id) {
              <li>
                <span><strong>{{ j.code }}</strong> &bull; {{ j.title }}</span>
                <button type="button" class="btn-icon btn-icon--danger" (click)="delJob(j.id)">&times;</button>
              </li>
            }
          </ul>
          <app-pagination-bar
            [pageNumber]="jobsPage()"
            [pageSize]="jobsSize()"
            [totalCount]="jobsRes.value()?.totalCount ?? 0"
            [totalPages]="jobsRes.value()?.totalPages ?? 0"
            [hasPreviousPage]="jobsRes.value()?.hasPreviousPage ?? false"
            [hasNextPage]="jobsRes.value()?.hasNextPage ?? false"
            [itemCount]="jobs().length"
            [showPageSize]="false"
            (pageChange)="jobsPage.set($event)" />
        </section>
      </div>

      <section class="card panel" style="margin-top: 1.25rem;" data-tour-id="org-chart">
        <h2>Workforce Reporting Chart</h2>
        <div class="chart-grid">
          @for (node of orgChart(); track node.employeeId) {
            <article class="org-node">
              <strong>{{ node.fullName }}</strong>
              <small>{{ node.jobTitle }} &bull; {{ node.department }}</small>
            </article>
          }
        </div>
        <app-pagination-bar
          [pageNumber]="chartPage()"
          [pageSize]="chartSize()"
          [totalCount]="chartRes.value()?.totalCount ?? 0"
          [totalPages]="chartRes.value()?.totalPages ?? 0"
          [hasPreviousPage]="chartRes.value()?.hasPreviousPage ?? false"
          [hasNextPage]="chartRes.value()?.hasNextPage ?? false"
          [itemCount]="orgChart().length"
          [pageSizeOptions]="[8, 12, 24, 48]"
          (pageChange)="chartPage.set($event)"
          (pageSizeChange)="chartSize.set($event); chartPage.set(1)" />
      </section>
    </main>
  `,
  styles: [`
    .org-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 1rem; }
    .panel { padding: 1.25rem; h2 { margin: 0 0 0.85rem; font-size: 1rem; } }
    .inline-form { display: flex; flex-wrap: wrap; gap: 0.45rem; margin-bottom: 0.85rem;
      input { flex: 1; min-width: 5.5rem; padding: 0.4rem 0.6rem; border: 1px solid var(--border-strong); border-radius: var(--radius-sm); font-size: 0.82rem; }
    }
    .item-list { list-style: none; margin: 0; padding: 0; display: flex; flex-direction: column; gap: 0.45rem;
      li { display: flex; justify-content: space-between; align-items: center; padding: 0.45rem 0.65rem; background: var(--bg-canvas); border-radius: var(--radius-sm); font-size: 0.82rem; }
    }
    .chart-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(14rem, 1fr)); gap: 0.75rem; }
    .org-node { padding: 0.75rem 0.9rem; border: 1px solid var(--border-subtle); border-radius: var(--radius-sm); background: var(--bg-canvas);
      strong { display: block; font-size: 0.875rem; }
      small { font-size: 0.78rem; color: var(--text-muted); }
    }
    @media (max-width: 960px) { .org-grid { grid-template-columns: 1fr; } }
  `]
})
export class OrganizationComponent {
  private readonly api = inject(EnterpriseApiService);
  private readonly toast = inject(ToastService);
  readonly i18n = inject(I18nService);

  readonly branchesPage = signal(1);
  readonly branchesSize = signal(8);
  readonly deptsPage = signal(1);
  readonly deptsSize = signal(8);
  readonly jobsPage = signal(1);
  readonly jobsSize = signal(8);
  readonly chartPage = signal(1);
  readonly chartSize = signal(12);

  readonly branchesRes = rxResource({
    request: () => ({ p: this.branchesPage(), s: this.branchesSize() }),
    loader: ({ request }) => this.api.getBranches(request.p, request.s)
  });
  readonly deptsRes = rxResource({
    request: () => ({ p: this.deptsPage(), s: this.deptsSize() }),
    loader: ({ request }) => this.api.getOrgDepartments(request.p, request.s)
  });
  readonly jobsRes = rxResource({
    request: () => ({ p: this.jobsPage(), s: this.jobsSize() }),
    loader: ({ request }) => this.api.getJobTitles(request.p, request.s)
  });
  readonly chartRes = rxResource({
    request: () => ({ p: this.chartPage(), s: this.chartSize() }),
    loader: ({ request }) => this.api.getOrgChart(request.p, request.s)
  });

  readonly branches = computed(() => this.branchesRes.value()?.items ?? []);
  readonly departments = computed(() => this.deptsRes.value()?.items ?? []);
  readonly jobs = computed(() => this.jobsRes.value()?.items ?? []);
  readonly orgChart = computed(() => this.chartRes.value()?.items ?? []);

  readonly branchForm = new FormGroup({
    code: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    city: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    country: new FormControl('', { nonNullable: true, validators: [Validators.required] })
  });

  readonly deptForm = new FormGroup({
    code: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    costCenter: new FormControl('', { nonNullable: true, validators: [Validators.required] })
  });

  readonly jobForm = new FormGroup({
    code: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    title: new FormControl('', { nonNullable: true, validators: [Validators.required] })
  });

  readonly tourSteps: TourStep[] = [
    {
      targetId: 'org-masters',
      titleKey: 'tour.org.1.title',
      descriptionKey: 'tour.org.1.desc',
      fallbackTitle: 'Standardize Branches, Departments & Job Titles',
      fallbackDescription: 'Maintain standardized Branches, Departments with cost centers, and Job Titles across your company.'
    },
    {
      targetId: 'org-chart',
      titleKey: 'tour.org.2.title',
      descriptionKey: 'tour.org.2.desc',
      fallbackTitle: 'Company Reporting Hierarchy',
      fallbackDescription: 'View managers and direct reporting lines across active teams.'
    }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('org.title'),
    tips: this.i18n.isRtl()
      ? [
          'أنشئ فروع الشركة ومدنها ودولها لتوزيع الموظفين عليها بدقة.',
          'عرّف الأقسام مع رموز مراكز التكلفة لتسهيل متابعة ميزانيات الرواتب لكل قسم.',
          'المسميات الوظيفية والفروع والأقسام المسجلة هنا تظهر تلقائياً في قوائم الاختيار داخل قالب الاستيراد في Excel.',
          'يعرض الهيكل التنظيمي بالأسفل المديرين والموظفين التابعين لهم بناءً على ربط المدير المباشر لكل موظف.'
        ]
      : [
          'Define office branches with city and country details so staff are clearly grouped by location.',
          'Assign short cost-center codes to departments to keep financial reporting organized.',
          'All Branches, Departments, and Job Titles configured here automatically appear inside Excel import dropdown lists.',
          'The Reporting Chart below automatically organizes active employees under their assigned direct managers.'
        ]
  }));

  addBranch(): void {
    this.api.createBranch(this.branchForm.getRawValue()).subscribe(() => {
      this.toast.success('Branch Added', 'Saved.');
      this.branchForm.reset();
      this.branchesRes.reload();
    });
  }
  delBranch(id: string): void {
    this.api.deleteBranch(id).subscribe(() => this.branchesRes.reload());
  }
  addDept(): void {
    this.api.createOrgDepartment(this.deptForm.getRawValue()).subscribe(() => {
      this.toast.success('Department Added', 'Saved.');
      this.deptForm.reset();
      this.deptsRes.reload();
    });
  }
  delDept(id: string): void {
    this.api.deleteOrgDepartment(id).subscribe(() => this.deptsRes.reload());
  }
  addJob(): void {
    this.api.createJobTitle(this.jobForm.getRawValue()).subscribe(() => {
      this.toast.success('Job Title Added', 'Saved.');
      this.jobForm.reset();
      this.jobsRes.reload();
    });
  }
  delJob(id: string): void {
    this.api.deleteJobTitle(id).subscribe(() => this.jobsRes.reload());
  }
}

