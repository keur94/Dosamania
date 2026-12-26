import { Injectable, signal, computed, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap, catchError, throwError } from 'rxjs';
import { AuthUser, LoginResponse, UserRole } from '../models/user.model';
import { getApiBaseUrl } from '../utils/api-url.util';

const TOKEN_KEY = 'dosamania_auth_token';
const USER_KEY = 'dosamania_auth_user';
const MAX_TIMEOUT_MS = 2147483647; // Max 32-bit signed int for setTimeout

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private logoutTimer: ReturnType<typeof setTimeout> | null = null;

  readonly token = signal<string | null>(null);
  readonly currentUser = signal<AuthUser | null>(null);

  readonly isAuthenticated = computed(() => {
    const t = this.token();
    const u = this.currentUser();
    return !!t && !!u && !this.isTokenExpired(t);
  });
  readonly isSuperAdmin = computed(() => this.currentUser()?.role === 'SuperAdmin');
  readonly isAdmin = computed(() => this.currentUser()?.role === 'Admin');
  readonly isCashier = computed(() => this.currentUser()?.role === 'Cashier');
  readonly isCaptain = computed(() => this.currentUser()?.role === 'Captain');

  constructor() {
    this.initFromStorage();

    if (typeof window !== 'undefined') {
      window.addEventListener('storage', (event: StorageEvent) => {
        if (event.key === TOKEN_KEY || event.key === USER_KEY) {
          this.initFromStorage();
          if (!this.isAuthenticated() && !window.location.pathname.startsWith('/login')) {
            this.router.navigate(['/login']);
          }
        }
      });
    }
  }

  private getTokenExpirationMs(token: string): number | null {
    try {
      const parts = token.split('.');
      if (parts.length !== 3) return null;

      let base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
      while (base64.length % 4 !== 0) {
        base64 += '=';
      }

      const payloadJson = atob(base64);
      const payload = JSON.parse(payloadJson) as { exp?: number };
      if (typeof payload.exp !== 'number') return null;

      return payload.exp * 1000;
    } catch {
      return null;
    }
  }

  isTokenExpired(token: string | null): boolean {
    if (!token) return true;
    const expMs = this.getTokenExpirationMs(token);
    if (expMs === null) return true;
    return Date.now() >= expMs;
  }

  private clearLogoutTimer(): void {
    if (this.logoutTimer) {
      clearTimeout(this.logoutTimer);
      this.logoutTimer = null;
    }
  }

  private scheduleAutoLogout(token: string): void {
    this.clearLogoutTimer();
    const expMs = this.getTokenExpirationMs(token);
    if (expMs === null) return;

    const remainingMs = expMs - Date.now();
    if (remainingMs <= 0) {
      this.logout();
      return;
    }

    const delay = Math.min(remainingMs, MAX_TIMEOUT_MS);
    this.logoutTimer = setTimeout(() => {
      if (this.isTokenExpired(this.token())) {
        this.logout();
      } else if (this.token()) {
        this.scheduleAutoLogout(this.token()!);
      }
    }, delay);
  }

  private clearStorage(): void {
    this.clearLogoutTimer();
    this.token.set(null);
    this.currentUser.set(null);
    if (typeof localStorage !== 'undefined') {
      localStorage.removeItem(TOKEN_KEY);
      localStorage.removeItem(USER_KEY);
    }
  }

  initFromStorage(): void {
    if (typeof localStorage === 'undefined') return;

    try {
      const storedToken = localStorage.getItem(TOKEN_KEY);
      const storedUser = localStorage.getItem(USER_KEY);

      if (storedToken && storedUser && !this.isTokenExpired(storedToken)) {
        this.token.set(storedToken);
        this.currentUser.set(JSON.parse(storedUser));
        this.scheduleAutoLogout(storedToken);
      } else {
        this.clearStorage();
      }
    } catch {
      this.clearStorage();
    }
  }

  ensureValidSession(): boolean {
    const t = this.token();
    const u = this.currentUser();
    if (!t || !u) {
      return false;
    }
    if (this.isTokenExpired(t)) {
      this.clearStorage();
      return false;
    }
    return true;
  }

  login(username: string, password: string): Observable<LoginResponse> {
    const url = `${getApiBaseUrl()}/auth/login`;
    return this.http.post<LoginResponse>(url, { username, password }).pipe(
      tap((res) => {
        if (res.token && res.user) {
          this.token.set(res.token);
          this.currentUser.set(res.user);
          if (typeof localStorage !== 'undefined') {
            localStorage.setItem(TOKEN_KEY, res.token);
            localStorage.setItem(USER_KEY, JSON.stringify(res.user));
          }
          this.scheduleAutoLogout(res.token);
        }
      }),
      catchError((err) => throwError(() => err))
    );
  }

  updateCurrentUser(updated: Partial<AuthUser>): void {
    const current = this.currentUser();
    if (!current) return;
    const nextUser: AuthUser = { ...current, ...updated };
    this.currentUser.set(nextUser);
    if (typeof localStorage !== 'undefined') {
      localStorage.setItem(USER_KEY, JSON.stringify(nextUser));
    }
  }

  logout(): void {
    this.clearStorage();
    this.router.navigate(['/login']);
  }

  getDefaultRouteForRole(role?: UserRole | string): string {
    const currentRole = role || this.currentUser()?.role;
    switch (currentRole) {
      case 'Captain':
        return '/tables';
      case 'Cashier':
        return '/pos';
      case 'Admin':
      case 'SuperAdmin':
      default:
        return '/dashboard';
    }
  }

  canAccessRoute(path: string, role?: UserRole | string): boolean {
    const currentRole = role || this.currentUser()?.role;
    if (!currentRole) return false;

    const normalizedPath = path.replace(/^\//, '').split('/')[0];

    // Kitchen Display System is hidden for now
    if (normalizedPath === 'kds') {
      return false;
    }

    switch (currentRole) {
      case 'SuperAdmin':
        // SuperAdmin can access everything including 'users'
        return true;

      case 'Admin':
        // Admin can access everything EXCEPT 'users' and 'upi-qr'
        return normalizedPath !== 'users' && normalizedPath !== 'upi-qr';

      case 'Cashier':
        // Cashier can access 'pos' and 'billing'
        return ['pos', 'billing'].includes(normalizedPath);

      case 'Captain':
        // Captain can access 'tables' and 'pos'
        return ['tables', 'pos'].includes(normalizedPath);

      default:
        return false;
    }
  }
}
