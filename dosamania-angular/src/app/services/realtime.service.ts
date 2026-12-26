import { Injectable, OnDestroy, signal } from '@angular/core';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel
} from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { PosSyncEvent } from '../models/dosamania.models';
import { getSignalRHubUrl } from '../utils/api-url.util';

export type RealtimeConnectionState = 'connecting' | 'connected' | 'reconnecting' | 'disconnected';

@Injectable({ providedIn: 'root' })
export class RealtimeService implements OnDestroy {
  private connection: HubConnection | null = null;
  private reconnectTimer: ReturnType<typeof setTimeout> | null = null;
  private isDestroyed = false;

  readonly connectionState = signal<RealtimeConnectionState>('disconnected');
  readonly connectionId = signal<string | null>(null);

  readonly events$ = new Subject<PosSyncEvent>();
  readonly reconnected$ = new Subject<void>();

  constructor() {
    if (typeof window !== 'undefined') {
      this.initConnection();
    }
  }

  private getHubUrl(): string {
    return getSignalRHubUrl();
  }

  private initConnection(): void {
    if (this.connection || this.isDestroyed) return;

    this.connection = new HubConnectionBuilder()
      .withUrl(this.getHubUrl())
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(LogLevel.Warning)
      .build();

    this.connection.on('PosStateChanged', (event: PosSyncEvent) => {
      this.events$.next(event);
    });

    this.connection.onreconnecting(() => {
      this.connectionState.set('reconnecting');
      this.connectionId.set(null);
    });

    this.connection.onreconnected((newConnectionId?: string) => {
      this.connectionState.set('connected');
      this.connectionId.set(newConnectionId ?? this.connection?.connectionId ?? null);
      this.reconnected$.next();
    });

    this.connection.onclose(() => {
      this.connectionState.set('disconnected');
      this.connectionId.set(null);
      this.scheduleStartRetry();
    });

    void this.startConnection();
  }

  private async startConnection(): Promise<void> {
    if (!this.connection || this.isDestroyed) return;
    if (this.connection.state !== HubConnectionState.Disconnected) return;

    this.connectionState.set('connecting');
    try {
      await this.connection.start();
      this.connectionState.set('connected');
      this.connectionId.set(this.connection.connectionId ?? null);
    } catch {
      this.connectionState.set('disconnected');
      this.connectionId.set(null);
      this.scheduleStartRetry();
    }
  }

  private scheduleStartRetry(): void {
    if (this.isDestroyed || this.reconnectTimer) return;
    this.reconnectTimer = setTimeout(() => {
      this.reconnectTimer = null;
      void this.startConnection();
    }, 5000);
  }

  ngOnDestroy(): void {
    this.isDestroyed = true;
    if (this.reconnectTimer) {
      clearTimeout(this.reconnectTimer);
      this.reconnectTimer = null;
    }
    if (this.connection) {
      void this.connection.stop();
      this.connection = null;
    }
    this.events$.complete();
    this.reconnected$.complete();
  }
}
