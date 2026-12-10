import { Injectable, inject, signal } from '@angular/core';
import type { HubConnection } from '@microsoft/signalr';
import { ImportProgressNotification } from '../models/enterprise.models';
import { AuthService } from './auth.service';

@Injectable({ providedIn: 'root' })
export class ImportSignalrService {
  private readonly auth = inject(AuthService);
  private connection: HubConnection | null = null;

  readonly connected = signal(false);
  readonly latestProgress = signal<ImportProgressNotification | null>(null);
  readonly latestCompleted = signal<ImportProgressNotification | null>(null);

  async start(): Promise<void> {
    const signalR = await import('@microsoft/signalr');

    if (this.connection) {
      if (this.connection.state === signalR.HubConnectionState.Disconnected) {
        await this.connection.start().catch(() => this.connected.set(false));
      }
      return;
    }

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/imports', {
        accessTokenFactory: () => this.auth.token() ?? ''
      })
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    this.connection.on('ImportProgress', (payload: ImportProgressNotification) => {
      this.latestProgress.set(payload);
    });

    this.connection.on('ImportCompleted', (payload: ImportProgressNotification) => {
      this.latestProgress.set(payload);
      this.latestCompleted.set(payload);
    });

    this.connection.onreconnected(() => this.connected.set(true));
    this.connection.onreconnecting(() => this.connected.set(false));
    this.connection.onclose(() => this.connected.set(false));

    try {
      await this.connection.start();
      this.connected.set(true);
    } catch {
      this.connected.set(false);
    }
  }

  async stop(): Promise<void> {
    if (!this.connection) return;
    try {
      await this.connection.stop();
    } finally {
      this.connected.set(false);
    }
  }
}

