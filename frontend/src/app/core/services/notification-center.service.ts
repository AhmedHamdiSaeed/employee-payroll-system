import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { AuthService } from './auth.service';
import { EnterpriseApiService } from './enterprise-api.service';
import { I18nService } from './i18n.service';
import { ImportSignalrService } from './import-signalr.service';
import { ToastService } from './toast.service';

export interface HeaderNotificationItem {
  id: string;
  title: string;
  message: string;
  createdAtUtc: string;
  isRead: boolean;
  route?: string;
}

@Injectable({ providedIn: 'root' })
export class NotificationCenterService {
  private readonly auth = inject(AuthService);
  private readonly api = inject(EnterpriseApiService);
  private readonly signalr = inject(ImportSignalrService);
  private readonly toast = inject(ToastService);
  private readonly i18n = inject(I18nService);

  private readonly liveItems = signal<HeaderNotificationItem[]>([]);
  private readonly historyItems = signal<HeaderNotificationItem[]>([]);
  private readonly readIds = signal<Set<string>>(new Set());
  private lastHandledBatchId: string | null = null;
  private isListening = false;

  readonly notifications = computed(() => {
    const read = this.readIds();
    const seen = new Set<string>();
    const combined: HeaderNotificationItem[] = [];

    for (const item of [...this.liveItems(), ...this.historyItems()]) {
      if (seen.has(item.id)) continue;
      seen.add(item.id);
      combined.push({ ...item, isRead: item.isRead || read.has(item.id) });
    }

    return combined;
  });

  readonly unreadCount = computed(() =>
    this.notifications().filter((n) => !n.isRead).length
  );

  constructor() {
    effect(() => {
      const authenticated = this.auth.isAuthenticated();
      const canReceiveImportAlerts = this.auth.isPayrollOperator();

      if (authenticated && canReceiveImportAlerts && !this.isListening) {
        this.isListening = true;
        void this.signalr.start();
      } else if (!authenticated && this.isListening) {
        this.isListening = false;
        this.liveItems.set([]);
        this.historyItems.set([]);
        this.readIds.set(new Set());
        void this.signalr.stop();
      }
    });

    effect(() => {
      const completed = this.signalr.latestCompleted();
      if (!completed || completed.batchId === this.lastHandledBatchId) {
        return;
      }

      this.lastHandledBatchId = completed.batchId;

      const isFailed = completed.status === 'Failed';
      const title = isFailed
        ? (this.i18n.isRtl() ? 'تعذر استيراد الملف' : 'Import Did Not Complete')
        : (this.i18n.isRtl() ? 'اكتمل استيراد الموظفين' : 'Employee Import Finished');
      const message =
        completed.message ??
        (this.i18n.isRtl()
          ? `تم استيراد ${completed.succeededRows} من أصل ${completed.totalRows} سجل من ${completed.fileName}.`
          : `Imported ${completed.succeededRows} of ${completed.totalRows} records from ${completed.fileName}.`);

      this.liveItems.update((prev) => [
        {
          id: completed.batchId,
          title,
          message,
          createdAtUtc: new Date().toISOString(),
          isRead: false,
          route: '/import'
        },
        ...prev
      ]);

      if (isFailed) {
        this.toast.error(title, message);
      } else {
        this.toast.success(title, message);
      }
    });
  }

  refreshFromServer(): void {
    if (!this.auth.isAuthenticated()) return;

    this.api.getNotifications(1, 20).subscribe({
      next: (paged) => {
        this.historyItems.set(
          paged.items.map((log) => ({
            id: log.id,
            title: log.subject,
            message: log.bodyPreview,
            createdAtUtc: log.createdAtUtc,
            isRead: true,
            route: log.subject.toLowerCase().includes('import') ? '/import' : '/assets-docs'
          }))
        );
      }
    });
  }

  markRead(id: string): void {
    this.readIds.update((prev) => {
      const next = new Set(prev);
      next.add(id);
      return next;
    });
  }

  markAllRead(): void {
    const allIds = this.notifications().map((n) => n.id);
    this.readIds.set(new Set(allIds));
  }
}

