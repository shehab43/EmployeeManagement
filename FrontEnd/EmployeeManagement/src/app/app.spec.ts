import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { routes } from './app.routes';
import { AuthService } from './auth/auth';

function signInAsHr(): void {
  TestBed.inject(AuthService).accept({ accessToken: 'test-token', expiresAt: new Date(Date.now() + 60_000).toISOString(), employeeId: 'hr', role: 'HR' });
}

describe('App', () => {
  it('creates the app shell', () => {
    expect(TestBed.createComponent(App).componentInstance).toBeTruthy();
  });

  it('opens the lazy create route and returns to a refreshed list', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()] });
    signInAsHr();
    const harness = await RouterTestingHarness.create('/employees/new');
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/departments').flush([]);
    http.expectOne('/api/pay-component-types').flush([]);
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe('Create employee');
    await harness.navigateByUrl('/employees');
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush({ items: [], pageNumber: 1, pageCount: 0, hasPreviousPage: false, hasNextPage: false });
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe('Employees');
    http.verify();
  });

  it('redirects the root to the lazy employee list', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()] });
    signInAsHr();
    const harness = await RouterTestingHarness.create('/');
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush({
      items: [], pageNumber: 1, pageCount: 0, hasPreviousPage: false, hasNextPage: false,
    });
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe('Employees');
    http.verify();
  });
});
