import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { InjectionToken, Service, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, tap, throwError } from 'rxjs';

export type AuthRole = 'HR' | 'Employee';
export interface LoginResponse {
  readonly accessToken: string;
  readonly expiresAt: string;
  readonly employeeId: string;
  readonly role: AuthRole;
}

export const BACKEND_API_URL = new InjectionToken<string>('Backend API URL', { providedIn: 'root', factory: () => '/api' });

@Service()
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly apiBase = inject(BACKEND_API_URL);
  private readonly session = signal<LoginResponse | null>(null);
  readonly isAuthenticated = computed(() => this.session() !== null && Date.parse(this.session()!.expiresAt) > Date.now());
  readonly role = computed(() => this.isAuthenticated() ? this.session()!.role : null);
  readonly employeeId = computed(() => this.isAuthenticated() ? this.session()!.employeeId : null);
  readonly accessDenied = signal(false);
  private expiryTimer: ReturnType<typeof setTimeout> | null = null;

  login(email: string, password: string): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.apiBase}/auth/login`, { email, password }).pipe(tap(response => this.accept(response)));
  }

  accept(response: LoginResponse): void {
    this.logout();
    this.session.set(response);
    const delay = Date.parse(response.expiresAt) - Date.now();
    if (delay <= 0) { this.logout(); return; }
    this.expiryTimer = setTimeout(() => {
      this.logout();
      void this.router.navigateByUrl('/login');
    }, Math.min(delay, 2_147_483_647));
  }

  token(): string | null {
    if (!this.isAuthenticated()) { this.logout(); return null; }
    return this.session()?.accessToken ?? null;
  }

  logout(): void {
    if (this.expiryTimer) clearTimeout(this.expiryTimer);
    this.expiryTimer = null;
    this.session.set(null);
    this.accessDenied.set(false);
  }
}

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const base = inject(BACKEND_API_URL).replace(/\/$/, '');
  const isBackend = request.url.startsWith(`${base}/`);
  const isLogin = request.url === `${base}/auth/login`;
  const token = isBackend && !isLogin ? auth.token() : null;
  const outgoing = token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;
  return next(outgoing).pipe(catchError((error: unknown) => {
    if (isBackend && error instanceof HttpErrorResponse) {
      if (error.status === 401 && !isLogin) { auth.logout(); void router.navigateByUrl('/login'); }
      if (error.status === 403) auth.accessDenied.set(true);
    }
    return throwError(() => error);
  }));
};
