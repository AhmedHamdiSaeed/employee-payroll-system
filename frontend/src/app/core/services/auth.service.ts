import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ChangePasswordPayload, LoginRequest, LoginResponse, UserInfo } from '../models/auth.models';

interface StoredSession {
  accessToken: string;
  refreshToken?: string;
  expiresAtUtc: string;
  user: UserInfo;
}

const STORAGE_KEY = 'payrollpro.auth.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = signal<StoredSession | null>(this.readStoredSession());

  readonly currentUser = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.accessToken ?? null);
  readonly refreshToken = computed(() => this.session()?.refreshToken ?? null);
  readonly isAuthenticated = computed(() => {
    const active = this.session();
    if (!active) {
      return false;
    }
    return new Date(active.expiresAtUtc).getTime() > Date.now();
  });
  readonly isHr = computed(() => this.currentUser()?.role === 'HR');
  readonly isEmployee = computed(() => this.currentUser()?.role === 'Employee');
  readonly isPayrollOperator = computed(() => {
    const r = this.currentUser()?.role;
    return r === 'HR' || r === 'PayrollClerk';
  });
  readonly isPayrollApprover = computed(() => {
    const r = this.currentUser()?.role;
    return r === 'HR' || r === 'FinanceApprover';
  });
  readonly isLeaveApprover = computed(() => {
    const r = this.currentUser()?.role;
    return r === 'HR' || r === 'DepartmentManager';
  });
  readonly isStaff = computed(() => {
    const r = this.currentUser()?.role;
    return r !== undefined && r !== 'Employee';
  });
  readonly employeeId = computed(() => this.currentUser()?.employeeId ?? null);

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${environment.apiBaseUrl}/auth/login`, request)
      .pipe(tap((response) => this.persistSession(response)));
  }

  refreshSession(): Observable<LoginResponse> {
    const refreshToken = this.refreshToken() ?? '';
    return this.http
      .post<LoginResponse>(`${environment.apiBaseUrl}/auth/refresh`, { refreshToken })
      .pipe(tap((response) => this.persistSession(response)));
  }

  changePassword(payload: ChangePasswordPayload): Observable<void> {
    return this.http.post<void>(`${environment.apiBaseUrl}/auth/change-password`, payload);
  }

  logout(redirectToLogin = true): void {
    localStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
    if (redirectToLogin) {
      void this.router.navigate(['/login']);
    }
  }

  getDefaultRoute(): string[] {
    const user = this.currentUser();
    if (!user) {
      return ['/login'];
    }
    if (user.role === 'HR') {
      return ['/employees'];
    }
    if (user.role === 'PayrollClerk') {
      return ['/payroll-runs'];
    }
    if (user.role === 'FinanceApprover') {
      return ['/analytics'];
    }
    if (user.role === 'DepartmentManager') {
      return ['/leaves'];
    }
    if (user.employeeId) {
      return ['/employees', user.employeeId, 'payslip'];
    }
    return ['/login'];
  }

  private persistSession(response: LoginResponse): void {
    const nextSession: StoredSession = {
      accessToken: response.accessToken,
      refreshToken: response.refreshToken,
      expiresAtUtc: response.expiresAtUtc,
      user: response.user
    };
    localStorage.setItem(STORAGE_KEY, JSON.stringify(nextSession));
    this.session.set(nextSession);
  }

  private readStoredSession(): StoredSession | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) {
        return null;
      }
      const parsed = JSON.parse(raw) as StoredSession;
      if (!parsed.accessToken || !parsed.expiresAtUtc || !parsed.user) {
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }
      if (new Date(parsed.expiresAtUtc).getTime() <= Date.now()) {
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }
      return parsed;
    } catch {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }
  }
}
