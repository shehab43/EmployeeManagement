import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AuthService, authInterceptor } from './auth';
import { hrGuard, payslipGuard } from './auth-guards';
import { ActivatedRouteSnapshot, RouterStateSnapshot } from '@angular/router';
import { Login } from './login';

describe('Authentication', () => {
  it('keeps the login token in memory and sends it only to the backend API', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([{ path: 'login', component: Login }]), provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()] });
    const auth = TestBed.inject(AuthService);
    const http = TestBed.inject(HttpTestingController);
    auth.login('alice.morgan@example.test', 'example').subscribe();
    http.expectOne('/api/auth/login').flush({ accessToken: 'token', expiresAt: new Date(Date.now() + 60_000).toISOString(),
      employeeId: '10000000-0000-0000-0000-000000000001', role: 'Employee' });
    expect(auth.isAuthenticated()).toBe(true);
    TestBed.inject(HttpClient).get('/api/employees/1/payslip').subscribe();
    expect(http.expectOne('/api/employees/1/payslip').request.headers.get('Authorization')).toBe('Bearer token');
    TestBed.inject(HttpClient).get('https://elsewhere.example.test/data').subscribe();
    expect(http.expectOne('https://elsewhere.example.test/data').request.headers.has('Authorization')).toBe(false);
    auth.logout();
    expect(auth.isAuthenticated()).toBe(false);
  });

  it('routes guests to login and restricts Employee to their own payslip', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient()] });
    const auth = TestBed.inject(AuthService);
    const state = {} as RouterStateSnapshot;
    const route = { paramMap: { get: () => 'other-employee' } } as unknown as ActivatedRouteSnapshot;
    expect(TestBed.runInInjectionContext(() => hrGuard(route, state)).toString()).toBe('/login');
    auth.accept({ accessToken: 'token', expiresAt: new Date(Date.now() + 60_000).toISOString(),
      employeeId: 'own-employee', role: 'Employee' });
    expect(TestBed.runInInjectionContext(() => payslipGuard(route, state)).toString()).toBe('/employees/own-employee/payslip');
    auth.logout();
  });

  it('clears a protected 401 but keeps the session on 403 and login 401', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([{ path: 'login', component: Login }]), provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()] });
    const auth = TestBed.inject(AuthService);
    const client = TestBed.inject(HttpClient);
    const http = TestBed.inject(HttpTestingController);
    auth.accept({ accessToken: 'token', expiresAt: new Date(Date.now() + 60_000).toISOString(), employeeId: 'alice', role: 'Employee' });
    client.get('/api/employees/alice/payslip').subscribe({ error: () => {} });
    http.expectOne('/api/employees/alice/payslip').flush({}, { status: 403, statusText: 'Forbidden' });
    expect(auth.isAuthenticated()).toBe(true);
    expect(auth.accessDenied()).toBe(true);
    auth.login('alice@example.test', 'wrong').subscribe({ error: () => {} });
    http.expectOne('/api/auth/login').flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(auth.isAuthenticated()).toBe(true);
    client.get('/api/employees/alice/payslip').subscribe({ error: () => {} });
    http.expectOne('/api/employees/alice/payslip').flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(auth.isAuthenticated()).toBe(false);
    http.verify();
  });

  it('rejects an expired in-memory token in guards', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient()] });
    const auth = TestBed.inject(AuthService);
    auth.accept({ accessToken: 'expired', expiresAt: new Date(Date.now() - 1000).toISOString(), employeeId: 'alice', role: 'HR' });
    const state = {} as RouterStateSnapshot;
    const route = {} as ActivatedRouteSnapshot;
    expect(TestBed.runInInjectionContext(() => hrGuard(route, state)).toString()).toBe('/login');
    expect(auth.token()).toBeNull();
  });

  it('returns to login when the access token expires on an open page', () => {
    vi.useFakeTimers();
    try {
      TestBed.configureTestingModule({ providers: [provideRouter([{ path: 'login', component: Login }]), provideHttpClient()] });
      const auth = TestBed.inject(AuthService);
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
      auth.accept({ accessToken: 'token', expiresAt: new Date(Date.now() + 1000).toISOString(), employeeId: 'alice', role: 'Employee' });
      vi.advanceTimersByTime(1001);
      expect(auth.isAuthenticated()).toBe(false);
      expect(navigate).toHaveBeenCalledWith('/login');
    } finally { vi.useRealTimers(); }
  });

  it('submits login credentials and redirects according to the returned role', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter([{ path: 'login', component: Login }]), provideHttpClient(), provideHttpClientTesting()] });
    const harness = await RouterTestingHarness.create('/login');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const http = TestBed.inject(HttpTestingController);
    const element = harness.routeNativeElement!;
    for (const role of ['HR', 'Employee'] as const) {
      element.querySelector<HTMLInputElement>('#login-email')!.value = 'alice@example.test';
      element.querySelector<HTMLInputElement>('#login-password')!.value = 'private';
      element.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
      const request = http.expectOne('/api/auth/login');
      expect(request.request.body).toEqual({ email: 'alice@example.test', password: 'private' });
      request.flush({ accessToken: 'token', expiresAt: new Date(Date.now() + 60_000).toISOString(), employeeId: 'alice', role });
      await harness.fixture.whenStable();
      expect(navigate).toHaveBeenLastCalledWith(role === 'HR' ? '/employees' : '/employees/alice/payslip');
    }
    http.verify();
  });
});
