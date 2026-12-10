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

type BracketFormGroup = FormGroup<{
  label: FormControl<string>;
  upTo: FormControl<number | null>;
  rate: FormControl<number>;
}>;

@Component({
  selector: 'app-settings-audit',
  standalone: true,
  imports: [DatePipe, ReactiveFormsModule, PageGuideBannerComponent],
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
      titleKey: 'settings.taxBrackets',
      descriptionKey: 'settings.guideDesc',
      fallbackTitle: 'Payroll Rules & Rates',
      fallbackDescription: 'Update currency, social insurance rates and caps, and tax brackets anytime.'
    },
    {
      targetId: 'settings-audit',
      titleKey: 'settings.auditTitle',
      descriptionKey: 'settings.subtitle',
      fallbackTitle: 'Activity Log',
      fallbackDescription: 'See who updated employee salaries, approved payroll runs, or adjusted rules.'
    }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('settings.title'),
    tips: this.i18n.isRtl()
      ? [
          'ترك حقل الحد الأعلى فارغاً في الشريحة الأخيرة يجعلها مفتوحة لأعلى دخل.',
          'يسجل سجل العمليات جميع التعديلات على الرواتب والمسيرات وإعدادات النظام.'
        ]
      : [
          'Leave the upper limit blank on your top tax bracket so it applies to all higher earnings.',
          'Every change to employee records, payroll runs, or rules is recorded in the Activity Log.'
        ]
  }));

  readonly settingsResource = rxResource({
    loader: () => this.enterpriseApi.getPayrollSettings()
  });

  readonly auditResource = rxResource({
    request: () => this.entityFilter(),
    loader: ({ request }) => this.enterpriseApi.getAuditLogs(1, 20, request)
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

