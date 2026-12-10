import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import {
  FormArray,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { finalize } from 'rxjs';
import { EnterpriseApiService } from '../../core/services/enterprise-api.service';
import { PageHelpTopic, TourStep } from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';
import { ToastService } from '../../core/services/toast.service';
import { PageGuideBannerComponent } from '../../shared/components/page-guide-banner.component';
import { PaginationBarComponent } from '../../shared/components/pagination-bar.component';

type BracketFormGroup = FormGroup<{
  label: FormControl<string>;
  upTo: FormControl<number | null>;
  rate: FormControl<number>;
}>;

@Component({
  selector: 'app-settings-audit',
  standalone: true,
  imports: [DatePipe, ReactiveFormsModule, PageGuideBannerComponent, PaginationBarComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page-container">
      <header class="page-header">
        <div>
          <h1>{{ i18n.t('settings.title') }}</h1>
          <p>{{ i18n.t('settings.subtitle') }}</p>
        </div>
      </header>

      <app-page-guide-banner
        pageKey="settings"
        [title]="i18n.t('settings.guideTitle')"
        [description]="i18n.t('settings.guideDesc')"
        [tourSteps]="tourSteps"
        [helpTopic]="helpTopic()" />

      <div class="settings-grid">
        <section class="card panel" data-tour-id="settings-form">
          <h2>{{ i18n.t('settings.taxBrackets') }}</h2>

          <form [formGroup]="form" (ngSubmit)="saveSettings()" class="settings-form">
            <div class="field-row">
              <div class="field">
                <label for="cfg-currency">{{ i18n.t('settings.currency') }}</label>
                <input id="cfg-currency" type="text" formControlName="currency" maxlength="3" />
              </div>

              <div class="field">
                <label for="cfg-siRate">{{ i18n.t('settings.siRate') }}</label>
                <input id="cfg-siRate" type="number" step="0.01" min="0" max="1" formControlName="socialInsuranceRate" />
              </div>

              <div class="field">
                <label for="cfg-siCap">{{ i18n.t('settings.siCap') }}</label>
                <input id="cfg-siCap" type="number" step="1" min="0" formControlName="socialInsuranceCap" />
              </div>
            </div>

            <div class="brackets-header">
              <strong>{{ i18n.t('settings.taxBrackets') }}</strong>
              <button type="button" class="btn btn--ghost btn--sm" (click)="addBracket()">
                {{ i18n.t('settings.addBracket') }}
              </button>
            </div>

            <div formArrayName="taxBrackets" class="brackets-list">
              @for (group of form.controls.taxBrackets.controls; track $index) {
                <div [formGroupName]="$index" class="bracket-row">
                  <input type="text" formControlName="label" placeholder="Tier Label" />
                  <input type="number" step="0.01" formControlName="upTo" placeholder="Up To (empty = top)" />
                  <input type="number" step="0.01" min="0" max="1" formControlName="rate" placeholder="Rate (0..1)" />
                  <button type="button" class="btn-icon btn-icon--danger" (click)="removeBracket($index)">&times;</button>
                </div>
              }
            </div>

            <div>
              <button type="submit" class="btn btn--primary" [disabled]="saving() || form.invalid">
                @if (saving()) { {{ i18n.t('common.saving') }} } @else { {{ i18n.t('settings.saveSettings') }} }
              </button>
            </div>
          </form>
        </section>

        <section class="card panel" data-tour-id="settings-audit">
          <header class="audit-header">
            <h2>{{ i18n.t('settings.auditTitle') }}</h2>
            <select [value]="entityFilter()" (change)="onEntityFilterChange($any($event.target).value)">
              <option value="">All Entities</option>
              <option value="Employee">Employee</option>
              <option value="PayrollRun">PayrollRun</option>
              <option value="PayrollAdjustment">PayrollAdjustment</option>
              <option value="PayrollConfiguration">PayrollConfiguration</option>
              <option value="AppUser">AppUser</option>
            </select>
          </header>

          @if (auditResource.isLoading()) {
            <div class="loading-state">
              <span class="spinner" aria-hidden="true"></span>
            </div>
          } @else {
            <div class="table-scroll">
              <table class="data-table">
                <thead>
                  <tr>
                    <th>When</th>
                    <th>Actor</th>
                    <th>Action</th>
                    <th>Summary</th>
                  </tr>
                </thead>
                <tbody>
                  @for (log of auditLogs(); track log.id) {
                    <tr>
                      <td class="nowrap">{{ log.occurredAtUtc | date:'short' }}</td>
                      <td>{{ log.actorEmail }}</td>
                      <td><span class="action-pill">{{ log.action }}</span></td>
                      <td>{{ log.summary }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>

            <app-pagination-bar
              [pageNumber]="auditPage()"
              [pageSize]="auditSize()"
              [totalCount]="auditResource.value()?.totalCount ?? 0"
              [totalPages]="auditResource.value()?.totalPages ?? 0"
              [hasPreviousPage]="auditResource.value()?.hasPreviousPage ?? false"
              [hasNextPage]="auditResource.value()?.hasNextPage ?? false"
              [itemCount]="auditLogs().length"
              (pageChange)="auditPage.set($event)"
              (pageSizeChange)="auditSize.set($event); auditPage.set(1)" />
          }
        </section>
      </div>
    </main>
  `,
  styles: [`
    .settings-grid {
      display: grid;
      gap: 1.5rem;
    }

    .panel {
      padding: 1.35rem;

      h2 {
        margin: 0 0 1rem;
        font-size: 1.05rem;
      }
    }

    .settings-form {
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }

    .field-row {
      display: grid;
      grid-template-columns: repeat(3, minmax(0, 1fr));
      gap: 0.85rem;
    }

    .brackets-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .brackets-list {
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
    }

    .bracket-row {
      display: grid;
      grid-template-columns: 1.6fr 1fr 0.8fr auto;
      gap: 0.5rem;
      align-items: center;

      input {
        padding: 0.45rem 0.65rem;
        border: 1px solid var(--border-strong);
        border-radius: var(--radius-sm);
        font: inherit;
        font-size: 0.85rem;
      }
    }

    .audit-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 1rem;

      h2 { margin: 0; }

      select {
        padding: 0.4rem 0.65rem;
        border: 1px solid var(--border-strong);
        border-radius: var(--radius-sm);
        font: inherit;
        font-size: 0.85rem;
      }
    }

    .table-scroll { overflow-x: auto; }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      text-align: start;

      th {
        padding: 0.7rem 0.85rem;
        font-size: 0.75rem;
        text-transform: uppercase;
        color: var(--text-muted);
        background: var(--bg-canvas);
        border-bottom: 1px solid var(--border-subtle);
      }

      td {
        padding: 0.7rem 0.85rem;
        border-bottom: 1px solid var(--border-subtle);
        font-size: 0.84rem;
      }
    }

    .nowrap { white-space: nowrap; }

    .action-pill {
      padding: 0.15rem 0.5rem;
      border-radius: 9999px;
      background: var(--accent-soft);
      color: var(--accent-primary);
      font-size: 0.72rem;
      font-weight: 700;
    }

    @media (max-width: 700px) {
      .field-row, .bracket-row { grid-template-columns: 1fr; }
    }
  `]
})
export class SettingsAuditComponent {
  private readonly enterpriseApi = inject(EnterpriseApiService);
  private readonly toast = inject(ToastService);
  readonly i18n = inject(I18nService);

  readonly saving = signal(false);
  readonly entityFilter = signal('');
  readonly auditPage = signal(1);
  readonly auditSize = signal(15);

  readonly form = new FormGroup({
    currency: new FormControl('USD', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(3), Validators.maxLength(3)]
    }),
    socialInsuranceRate: new FormControl(0.08, {
      nonNullable: true,
      validators: [Validators.required, Validators.min(0), Validators.max(1)]
    }),
    socialInsuranceCap: new FormControl<number | null>(400),
    taxBrackets: new FormArray<BracketFormGroup>([])
  });

  readonly tourSteps: TourStep[] = [
    {
      targetId: 'settings-form',
      titleKey: 'tour.settings.1.title',
      descriptionKey: 'tour.settings.1.desc',
      fallbackTitle: 'Configure Currency, Insurance & Tax Brackets',
      fallbackDescription: 'Update currency, social insurance rates and caps, and tax brackets anytime.'
    },
    {
      targetId: 'settings-audit',
      titleKey: 'tour.settings.2.title',
      descriptionKey: 'tour.settings.2.desc',
      fallbackTitle: 'Complete Activity & Compliance Log',
      fallbackDescription: 'See who updated employee salaries, approved payroll runs, or adjusted rules.'
    }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('settings.title'),
    tips: this.i18n.isRtl()
      ? [
          'حدّد العملة الرسمية ونسبة التأمين الاجتماعي (مثلاً 0.08 لـ 8%) والحد الأقصى الشهري للاقتطاع التأميني.',
          'رتّب شرائح الضريبة التصاعدية تصاعدياً؛ اترك الحد الأعلى للشريحة الأخيرة فارغاً لتطبيقها على أي مبلغ أعلى.',
          'تُطبَّق الإعدادات الجديدة فوراً على الأشهر المفتوحة والمسودات، بينما تبقى مسيرات الرواتب المعتمدة سابقاً ثابتة كما صدرت.',
          'يسجّل سجل العمليات كل تغيير مهم (إضافة موظف، تعديل راتب، اعتماد إجازة أو مسير رواتب، أو تحديث الضرائب) مع اسم المسؤول والوقت.'
        ]
      : [
          'Set the payroll currency, social insurance rate (for example, 0.08 for 8%), and an optional maximum monthly cap.',
          'Order progressive tax brackets from lowest to highest, and leave the upper limit blank on the top bracket to apply to all higher incomes.',
          'Saving new rules takes effect immediately on open months and draft runs without altering any previously finalized payrolls.',
          'Use the Activity Log filters below to trace who created, edited, approved, or archived any record along with exact timestamps.'
        ]
  }));

  readonly settingsResource = rxResource({
    loader: () => this.enterpriseApi.getPayrollSettings()
  });

  readonly auditResource = rxResource({
    request: () => ({ filter: this.entityFilter(), p: this.auditPage(), s: this.auditSize() }),
    loader: ({ request }) => this.enterpriseApi.getAuditLogs(request.p, request.s, request.filter)
  });

  readonly auditLogs = computed(() => this.auditResource.value()?.items ?? []);

  constructor() {
    effect(() => {
      const cfg = this.settingsResource.value();
      if (!cfg) return;

      this.form.patchValue({
        currency: cfg.currency,
        socialInsuranceRate: cfg.socialInsuranceRate,
        socialInsuranceCap: cfg.socialInsuranceCap
      });

      this.form.controls.taxBrackets.clear();
      for (const b of cfg.taxBrackets) {
        this.addBracket(b.label, b.upTo, b.rate);
      }
    });
  }

  addBracket(label = '', upTo: number | null = null, rate = 0.1): void {
    this.form.controls.taxBrackets.push(
      new FormGroup({
        label: new FormControl(label, { nonNullable: true, validators: [Validators.required] }),
        upTo: new FormControl<number | null>(upTo),
        rate: new FormControl(rate, {
          nonNullable: true,
          validators: [Validators.required, Validators.min(0), Validators.max(1)]
        })
      })
    );
  }

  removeBracket(index: number): void {
    this.form.controls.taxBrackets.removeAt(index);
  }

  onEntityFilterChange(value: string): void {
    this.entityFilter.set(value);
    this.auditPage.set(1);
  }

  saveSettings(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.saving.set(true);

    this.enterpriseApi
      .updatePayrollSettings({
        currency: raw.currency.toUpperCase(),
        socialInsuranceRate: Number(raw.socialInsuranceRate),
        socialInsuranceCap: raw.socialInsuranceCap !== null && raw.socialInsuranceCap !== undefined && String(raw.socialInsuranceCap) !== ''
          ? Number(raw.socialInsuranceCap)
          : null,
        taxBrackets: raw.taxBrackets.map((b) => ({
          label: b.label.trim(),
          upTo: b.upTo !== null && b.upTo !== undefined && String(b.upTo) !== '' ? Number(b.upTo) : null,
          rate: Number(b.rate)
        }))
      })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.toast.success('Settings Saved', 'Active payroll rules updated.');
          this.settingsResource.reload();
          this.auditResource.reload();
        }
      });
  }
}

