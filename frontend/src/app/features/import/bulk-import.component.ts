import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  OnDestroy,
  OnInit,
  computed,
  effect,
  inject,
  signal
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { ImportBatch } from '../../core/models/enterprise.models';
import { EnterpriseApiService } from '../../core/services/enterprise-api.service';
import { PageHelpTopic, TourStep } from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';
import { ImportSignalrService } from '../../core/services/import-signalr.service';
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

        <span class="rt-pill" [class.rt-pill--online]="signalr.connected()">
          <span class="rt-dot"></span>
          @if (signalr.connected()) {
            {{ i18n.isRtl() ? 'الإشعارات الفورية مفعلة' : 'Live Notifications Active' }}
          } @else {
            {{ i18n.isRtl() ? 'جاري الاتصال بالإشعارات...' : 'Connecting to Notifications...' }}
          }
        </span>
      </header>

      <app-page-guide-banner
        pageKey="import"
        [title]="i18n.t('import.guideTitle')"
        [description]="i18n.t('import.guideDesc')"
        [tourSteps]="tourSteps"
        [helpTopic]="helpTopic()" />

      <section class="card import-box" data-tour-id="import-steps">
        <div class="step-row">
          <button
            type="button"
            class="btn btn--ghost"
            (click)="downloadTemplate(1)">
            {{ i18n.t('import.downloadTemplate') }}
          </button>

          <button
            type="button"
            class="btn btn--ghost"
            [disabled]="downloadingSample()"
            (click)="downloadTemplate(1000)">
            @if (downloadingSample()) {
              {{ i18n.t('common.loading') }}
            } @else {
              {{ i18n.t('import.downloadSample1000') }}
            }
          </button>

          <label class="file-picker">
            <input
              type="file"
              accept=".xlsx,.csv,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet,text/csv"
              (change)="onFileSelected($event)" />
            <span>{{ selectedFile()?.name ?? (i18n.isRtl() ? 'اختر ملف Excel أو CSV...' : 'Choose Excel (.xlsx) or CSV file...') }}</span>
          </label>

          <button
            type="button"
            class="btn btn--primary"
            data-tour-id="import-upload-btn"
            [disabled]="uploading() || !selectedFile()"
            (click)="uploadFile()">
            @if (uploading()) { {{ i18n.t('common.loading') }} } @else { {{ i18n.t('import.uploadBtn') }} }
          </button>
        </div>

        @if (queuedBanner(); as queued) {
          <div class="queued-alert" role="status">
            <strong>{{ i18n.t('import.queuedTitle') }} (#{{ queued.hangfireJobId ?? queued.id.slice(0, 8) }})</strong>
            <p>{{ i18n.t('import.queuedDesc') }}</p>
          </div>
        }

        @if (activeProgress(); as prog) {
          <div class="progress-panel" data-tour-id="import-live-progress">
            <div class="progress-panel__top">
              <strong>{{ prog.fileName }} — {{ prog.status }}</strong>
              <span class="mono">{{ prog.processedRows }} / {{ prog.totalRows || '?' }}</span>
            </div>
            @if (prog.totalRows > 0) {
              <div class="progress-track">
                <div
                  class="progress-fill"
                  [style.width.%]="(prog.processedRows * 100) / prog.totalRows"></div>
              </div>
            }
            @if (prog.message) {
              <small class="progress-msg">{{ prog.message }}</small>
            }
          </div>
        }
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
                  <th>Status</th>
                  <th>Reference #</th>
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
                    <td>
                      <span class="status-badge" [class]="'status-badge status-badge--' + item.status.toLowerCase()">
                        {{ item.status }}
                      </span>
                    </td>
                    <td class="mono">{{ item.hangfireJobId ?? '—' }}</td>
                    <td>{{ item.uploadedByEmail }}</td>
                    <td class="num mono">{{ item.totalRows }}</td>
                    <td class="num mono ok">{{ item.succeededRows }}</td>
                    <td class="num mono err">{{ item.failedRows }}</td>
                    <td class="actions-col">
                      <button
                        type="button"
                        class="btn btn--ghost btn--sm"
                        [disabled]="item.status === 'Queued' || item.status === 'Processing'"
                        (click)="downloadReport(item.id)">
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
    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      flex-wrap: wrap;
      gap: 1rem;
    }

    .rt-pill {
      display: inline-flex;
      align-items: center;
      gap: 0.45rem;
      padding: 0.35rem 0.75rem;
      border-radius: 999px;
      font-size: 0.78rem;
      font-weight: 600;
      border: 1px solid var(--border-subtle);
      background: var(--bg-surface);
      color: var(--text-muted);
    }

    .rt-dot {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background: var(--text-muted);
    }

    .rt-pill--online {
      color: #0f766e;
      border-color: #99f6e4;
      background: #f0fdfa;
      .rt-dot { background: #10b981; }
    }

    .import-box {
      padding: 1.5rem;
      margin-bottom: 1.5rem;
    }

    .step-row {
      display: flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 0.75rem;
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

    .queued-alert {
      margin-top: 1rem;
      padding: 0.85rem 1rem;
      border-radius: var(--radius-sm);
      background: #eff6ff;
      border: 1px solid #bfdbfe;
      color: #1e3a8a;

      p { margin: 0.25rem 0 0; font-size: 0.85rem; }
    }

    .progress-panel {
      margin-top: 1rem;
      padding: 0.85rem 1rem;
      border-radius: var(--radius-sm);
      background: var(--bg-canvas);
      border: 1px solid var(--border-subtle);
    }

    .progress-panel__top {
      display: flex;
      justify-content: space-between;
      font-size: 0.85rem;
      margin-bottom: 0.45rem;
    }

    .progress-track {
      height: 8px;
      border-radius: 999px;
      background: var(--border-subtle);
      overflow: hidden;
    }

    .progress-fill {
      height: 100%;
      background: #0f766e;
      transition: width 220ms ease;
    }

    .progress-msg {
      display: block;
      margin-top: 0.4rem;
      font-size: 0.78rem;
      color: var(--text-muted);
    }

    .card-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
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

    .status-badge {
      display: inline-block;
      padding: 0.2rem 0.55rem;
      border-radius: 999px;
      font-size: 0.75rem;
      font-weight: 600;
    }

    .status-badge--queued { background: #fef3c7; color: #92400e; }
    .status-badge--processing { background: #dbeafe; color: #1e40af; }
    .status-badge--completed { background: #d1fae5; color: #065f46; }
    .status-badge--failed { background: #fee2e2; color: #991b1b; }
  `]
})
export class BulkImportComponent implements OnInit, OnDestroy {
  private readonly api = inject(EnterpriseApiService);
  private readonly toast = inject(ToastService);
  readonly signalr = inject(ImportSignalrService);
  readonly i18n = inject(I18nService);

  readonly selectedFile = signal<File | null>(null);
  readonly uploading = signal(false);
  readonly downloadingSample = signal(false);
  readonly queuedBanner = signal<ImportBatch | null>(null);
  readonly activeProgress = signal(this.signalr.latestProgress());

  readonly historyResource = rxResource({
    loader: () => this.api.getImportHistory()
  });

  readonly history = computed(() => this.historyResource.value() ?? []);

  readonly tourSteps: TourStep[] = [
    {
      targetId: 'import-steps',
      titleKey: 'import.downloadTemplate',
      descriptionKey: 'import.guideDesc',
      fallbackTitle: 'Formatted Excel Template (* = Required)',
      fallbackDescription:
        'Download the Excel workbook: required fields in the blue header below the yellow instructions are marked with a red asterisk (*). All columns are checked automatically when uploaded.'
    },
    {
      targetId: 'import-upload-btn',
      titleKey: 'import.uploadBtn',
      descriptionKey: 'import.queuedDesc',
      fallbackTitle: 'Background Processing & Instant Alerts',
      fallbackDescription:
        'Large files are processed in the background so you can continue working. As soon as your import finishes, the system sends you an instant notification and refreshes your history automatically.'
    },
    {
      targetId: 'import-history',
      titleKey: 'import.historyTitle',
      descriptionKey: 'import.subtitle',
      fallbackTitle: 'Live Status & Result Reports',
      fallbackDescription:
        'Track each upload status in real time and download a row-by-row summary report of imported and skipped records.'
    }
  ];

  readonly helpTopic = computed<PageHelpTopic>(() => ({
    title: this.i18n.t('import.title'),
    tips: this.i18n.isRtl()
      ? [
          'يحتوي ملف Excel على شريط إرشادات أصفر وصف عناوين أزرق فاتح، مع نجمة حمراء (*) على كل عمود إلزامي.',
          'تُفحص جميع الأعمدة تلقائياً عند الرفع (الاسم، البريد، القسم، تاريخ التعيين، الراتب، الفرع، المدير المباشر، والبيانات البنكية).',
          'تعمل عملية الاستيراد في الخلفية وسنرسل لك إشعاراً فورياً بمجرد انتهائها مع تحديث جدول النتائج تلقائياً.'
        ]
      : [
          'The Excel template includes a yellow guidance banner, light-blue header row, dropdown lists, and a red asterisk (*) on every required column.',
          'Every column is verified automatically on upload (name, email, department, hire date, salary, branch, manager email, and bank details).',
          'Processing runs in the background so you do not have to wait on screen — you will receive a live notification as soon as it finishes.'
        ]
  }));

  private lastHandledCompletedBatchId: string | null = null;

  constructor() {
    effect(() => {
      const progress = this.signalr.latestProgress();
      this.activeProgress.set(progress);
    });

    effect(() => {
      const completed = this.signalr.latestCompleted();
      if (!completed || completed.batchId === this.lastHandledCompletedBatchId) {
        return;
      }

      this.lastHandledCompletedBatchId = completed.batchId;
      this.queuedBanner.set(null);

      if (completed.status === 'Failed') {
        this.toast.error('Import Failed', completed.message ?? `${completed.fileName} failed during background import.`);
      } else {
        this.toast.success(
          this.i18n.isRtl() ? 'اكتمل الاستيراد' : 'Import Notification — Finished',
          completed.message ?? `${completed.succeededRows}/${completed.totalRows} employees imported from ${completed.fileName}.`
        );
      }

      this.historyResource.reload();
    });
  }

  ngOnInit(): void {
    void this.signalr.start();
  }

  ngOnDestroy(): void {
    void this.signalr.stop();
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFile.set(input.files?.[0] ?? null);
  }

  downloadTemplate(sampleRows: number): void {
    if (sampleRows > 1) {
      this.downloadingSample.set(true);
    }

    this.api
      .downloadImportTemplate(sampleRows, 'xlsx')
      .pipe(finalize(() => this.downloadingSample.set(false)))
      .subscribe((blob) => {
        const name = sampleRows > 1
          ? `employees-sample-${sampleRows}.xlsx`
          : 'employees-import-template.xlsx';
        this.saveBlob(blob, name);
      });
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
          this.queuedBanner.set(batch);
          this.toast.info(this.i18n.t('import.queuedTitle'), this.i18n.t('import.queuedDesc'));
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
