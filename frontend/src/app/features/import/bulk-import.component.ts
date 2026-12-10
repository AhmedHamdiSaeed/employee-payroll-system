import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { EnterpriseApiService } from '../../core/services/enterprise-api.service';
import { PageHelpTopic, TourStep } from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';
import { ToastService } from '../../core/services/toast.service';
import { PageGuideBannerComponent } from '../../shared/components/page-guide-banner.component';

@Component({
  selector: 'app-bulk-import',
  standalone: true,
  imports: [DatePipe, PageGuideBannerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page-container">
      <header class="page-header">
        <div>
          <h1>{{ i18n.t('import.title') }}</h1>
          <p>{{ i18n.t('import.subtitle') }}</p>
        </div>
      </header>

      <app-page-guide-banner
        pageKey="import"
        [title]="i18n.t('import.guideTitle')"
        [description]="i18n.t('import.guideDesc')"
        [tourSteps]="tourSteps"
        [helpTopic]="helpTopic()" />

      <section class="card import-box" data-tour-id="import-steps">
        <div class="step-row">
          <button type="button" class="btn btn--ghost" (click)="downloadTemplate()">
            {{ i18n.t('import.downloadTemplate') }}
          </button>

          <label class="file-picker">
            <input type="file" accept=".csv,text/csv" (change)="onFileSelected($event)" />
            <span>{{ selectedFile()?.name ?? 'Choose .csv file...' }}</span>
          </label>

          <button
            type="button"
            class="btn btn--primary"
            [disabled]="uploading() || !selectedFile()"
            (click)="uploadFile()">
            @if (uploading()) { {{ i18n.t('common.loading') }} } @else { {{ i18n.t('import.uploadBtn') }} }
          </button>
        </div>
      </section>

      <section class="card table-card" data-tour-id="import-history">
        <header class="card-header">
          <h2>{{ i18n.t('import.historyTitle') }}</h2>
        </header>

        @if (historyResource.isLoading()) {
          <div class="loading-state"><span class="spinner"></span></div>
        } @else if (history().length === 0) {
          <div class="empty-state"><p>No import batches uploaded yet.</p></div>
        } @else {
          <div class="table-scroll">
            <table class="data-table">
              <thead>
                <tr>
                  <th>Date</th>
                  <th>File</th>
                  <th>Uploaded By</th>
                  <th class="num">Total</th>
                  <th class="num">Succeeded</th>
                  <th class="num">Failed / Skipped</th>
                  <th class="actions-col">Report</th>
                </tr>
              </thead>
              <tbody>
                @for (item of history(); track item.id) {
                  <tr>
                    <td>{{ item.createdAtUtc | date:'short' }}</td>
                    <td><strong>{{ item.fileName }}</strong></td>
                    <td>{{ item.uploadedByEmail }}</td>
                    <td class="num mono">{{ item.totalRows }}</td>
                    <td class="num mono ok">{{ item.succeededRows }}</td>
                    <td class="num mono err">{{ item.failedRows }}</td>
                    <td class="actions-col">
                      <button type="button" class="btn btn--ghost btn--sm" (click)="downloadReport(item.id)">
                        Download CSV
                      </button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </section>
    </main>
  `,
  styles: [`
    .import-box {
      padding: 1.5rem;
      margin-bottom: 1.5rem;
    }

    .step-row {
      display: flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 1rem;
    }

    .file-picker {
      display: inline-flex;
      align-items: center;
      padding: 0.5rem 0.9rem;
      border: 1px dashed var(--border-strong);
      border-radius: var(--radius-sm);
      background: var(--bg-canvas);
      cursor: pointer;
      font-size: 0.85rem;

      input { display: none; }
    }

    .card-header {
      padding: 1rem 1.25rem;
      border-bottom: 1px solid var(--border-subtle);

      h2 { margin: 0; font-size: 1.05rem; }
    }

    .table-card { overflow: hidden; }
    .table-scroll { overflow-x: auto; }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      text-align: start;

      th {
        padding: 0.8rem 1rem;
        font-size: 0.75rem;
        text-transform: uppercase;
        color: var(--text-muted);
        background: var(--bg-canvas);
        border-bottom: 1px solid var(--border-subtle);
      }

      td {
        padding: 0.8rem 1rem;
        border-bottom: 1px solid var(--border-subtle);
        font-size: 0.85rem;
      }

      .num { text-align: end; }
      .actions-col { text-align: end; }
      .ok { color: var(--color-success); font-weight: 700; }
      .err { color: var(--color-danger); font-weight: 700; }
    }
  `]
})
export class BulkImportComponent {
  private readonly api = inject(EnterpriseApiService);
  private readonly toast = inject(ToastService);
  readonly i18n = inject(I18nService);

  readonly selectedFile = signal<File | null>(null);
  readonly uploading = signal(false);

  readonly historyResource = rxResource({
    loader: () => this.api.getImportHistory()
  });

  readonly history = computed(() => this.historyResource.value() ?? []);

  readonly tourSteps: TourStep[] = [
    {
      targetId: 'import-steps',
      titleKey: 'import.downloadTemplate',
      descriptionKey: 'import.guideDesc',
      fallbackTitle: 'Template & Upload',
      fallbackDescription: 'Download the CSV template, populate rows, and upload to validate and import employees.'
    },
    {
      targetId: 'import-history',
      titleKey: 'import.historyTitle',
      descriptionKey: 'import.subtitle',
      fallbackTitle: 'Import Audit & Reports',
      fallbackDescription: 'Inspect succeeded/failed row counts and download row-by-row validation reports.'
    }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('import.title'),
    tips: this.i18n.isRtl()
      ? [
          'تنسيق التاريخ المطلوب في القالب هو YYYY-MM-DD.',
          'تُحفظ الصفوف الصحيحة مباشرة حتى لو احتوى الملف على صفوف غير صالحة.'
        ]
      : [
          'Use yyyy-MM-dd format for HireDate inside the CSV template.',
          'Valid rows are committed even if some rows fail validation or have duplicate emails.'
        ]
  }));

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFile.set(input.files?.[0] ?? null);
  }

  downloadTemplate(): void {
    this.api.downloadImportTemplate().subscribe((blob) => this.saveBlob(blob, 'employees-import-template.csv'));
  }

  uploadFile(): void {
    const file = this.selectedFile();
    if (!file) return;

    this.uploading.set(true);
    this.api
      .uploadEmployeesCsv(file)
      .pipe(finalize(() => this.uploading.set(false)))
      .subscribe({
        next: (batch) => {
          this.toast.success('Import Complete', `${batch.succeededRows}/${batch.totalRows} employees imported.`);
          this.selectedFile.set(null);
          this.historyResource.reload();
        }
      });
  }

  downloadReport(id: string): void {
    this.api.downloadImportReport(id).subscribe((blob) => this.saveBlob(blob, `import-report-${id}.csv`));
  }

  private saveBlob(blob: Blob, name: string): void {
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = name;
    a.click();
    URL.revokeObjectURL(url);
  }
}

