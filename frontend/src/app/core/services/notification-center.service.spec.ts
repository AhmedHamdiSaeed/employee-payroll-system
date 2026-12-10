import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ImportProgressNotification } from '../models/enterprise.models';
import { AuthService } from './auth.service';
import { ImportSignalrService } from './import-signalr.service';
import { NotificationCenterService } from './notification-center.service';
import { ToastService } from './toast.service';

describe('NotificationCenterService', () => {
  it('adds an unread notification and triggers a toast when a background import finishes', () => {
    const latestCompleted = signal<ImportProgressNotification | null>(null);
    const mockSignalr = {
      connected: signal(true),
      latestProgress: signal<ImportProgressNotification | null>(null),
      latestCompleted,
      start: () => Promise.resolve(),
      stop: () => Promise.resolve()
    };

    const mockAuth = {
      isAuthenticated: signal(true),
      isPayrollOperator: signal(true),
      token: signal('tok')
    };

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ImportSignalrService, useValue: mockSignalr },
        { provide: AuthService, useValue: mockAuth }
      ]
    });

    const center = TestBed.inject(NotificationCenterService);
    const toast = TestBed.inject(ToastService);

    latestCompleted.set({
      batchId: 'batch-100',
      fileName: 'staff-1000.xlsx',
      status: 'Completed',
      processedRows: 1000,
      totalRows: 1000,
      succeededRows: 998,
      failedRows: 2,
      uploadedByEmail: 'clerk@payrollpro.local',
      message: 'Imported 998 of 1000 employees.'
    });
    TestBed.flushEffects();

    expect(center.unreadCount()).toBe(1);
    expect(center.notifications()[0].title).toBe('Employee Import Finished');
    expect(toast.toasts().length).toBeGreaterThan(0);

    center.markAllRead();
    expect(center.unreadCount()).toBe(0);
  });
});

