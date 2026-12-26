import { Injectable, inject, signal, effect } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, tap } from 'rxjs';
import {
  UpiQrCodeDto,
  CreateUpiQrCodeRequest,
  UpdateUpiQrCodeRequest
} from '../models/dosamania.models';
import { SKIP_LOADING } from '../interceptors/loading.interceptor';
import { AuthService } from './auth.service';
import { RealtimeService } from './realtime.service';
import { getApiBaseUrl } from '../utils/api-url.util';

@Injectable({ providedIn: 'root' })
export class UpiQrService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly realtime = inject(RealtimeService);

  readonly qrCodes = signal<UpiQrCodeDto[]>([]);
  readonly selectedQr = signal<UpiQrCodeDto | null>(null);

  constructor() {
    effect(() => {
      if (this.auth.isAuthenticated()) {
        this.loadSelectedQr(true);
      } else {
        this.selectedQr.set(null);
        this.qrCodes.set([]);
      }
    });

    this.realtime.events$
      .pipe(takeUntilDestroyed())
      .subscribe(event => {
        if (event.eventType === 'UpiQrCodesUpdated' && this.auth.isAuthenticated()) {
          this.loadSelectedQr(true);
          if (this.auth.isSuperAdmin()) {
            this.loadAllQrCodes(true);
          }
        }
      });

    this.realtime.reconnected$
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        if (this.auth.isAuthenticated()) {
          this.loadSelectedQr(true);
        }
      });
  }

  private silentContext(silent: boolean): HttpContext | undefined {
    return silent ? new HttpContext().set(SKIP_LOADING, true) : undefined;
  }

  loadSelectedQr(silent: boolean = false): void {
    this.http
      .get<UpiQrCodeDto | null>(`${getApiBaseUrl()}/upiqrcodes/selected`, {
        context: this.silentContext(silent)
      })
      .subscribe({
        next: data => this.selectedQr.set(data ?? null),
        error: () => {
          // Non-blocking: billing can still proceed or show unconfigured message
        }
      });
  }

  fetchSelectedQr(): Observable<UpiQrCodeDto | null> {
    return this.http.get<UpiQrCodeDto | null>(`${getApiBaseUrl()}/upiqrcodes/selected`).pipe(
      tap(data => this.selectedQr.set(data ?? null))
    );
  }

  loadAllQrCodes(silent: boolean = false): void {
    this.http
      .get<UpiQrCodeDto[]>(`${getApiBaseUrl()}/upiqrcodes`, {
        context: this.silentContext(silent)
      })
      .subscribe({
        next: data => {
          this.qrCodes.set(data);
          const activeSelected = data.find(q => q.isActive && q.isSelected) ?? null;
          this.selectedQr.set(activeSelected);
        },
        error: err => console.error('Failed to load UPI QR codes', err)
      });
  }

  getAll(): Observable<UpiQrCodeDto[]> {
    return this.http.get<UpiQrCodeDto[]>(`${getApiBaseUrl()}/upiqrcodes`).pipe(
      tap(data => {
        this.qrCodes.set(data);
        const activeSelected = data.find(q => q.isActive && q.isSelected) ?? null;
        this.selectedQr.set(activeSelected);
      })
    );
  }

  create(req: CreateUpiQrCodeRequest): Observable<UpiQrCodeDto> {
    return this.http.post<UpiQrCodeDto>(`${getApiBaseUrl()}/upiqrcodes`, req).pipe(
      tap(() => this.loadAllQrCodes(true))
    );
  }

  update(id: number, req: UpdateUpiQrCodeRequest): Observable<UpiQrCodeDto> {
    return this.http.put<UpiQrCodeDto>(`${getApiBaseUrl()}/upiqrcodes/${id}`, req).pipe(
      tap(() => this.loadAllQrCodes(true))
    );
  }

  setActive(id: number, isActive: boolean): Observable<UpiQrCodeDto> {
    return this.http.put<UpiQrCodeDto>(`${getApiBaseUrl()}/upiqrcodes/${id}/active`, { isActive }).pipe(
      tap(() => this.loadAllQrCodes(true))
    );
  }

  select(id: number): Observable<UpiQrCodeDto> {
    return this.http.put<UpiQrCodeDto>(`${getApiBaseUrl()}/upiqrcodes/${id}/select`, {}).pipe(
      tap(selected => {
        this.selectedQr.set(selected);
        this.loadAllQrCodes(true);
      })
    );
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${getApiBaseUrl()}/upiqrcodes/${id}`).pipe(
      tap(() => this.loadAllQrCodes(true))
    );
  }
}
