import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { AuthService } from '../../auth/auth';

function signInAsHr(): void {
  TestBed.inject(AuthService).accept({ accessToken: 'test-token', expiresAt: new Date(Date.now() + 60_000).toISOString(), employeeId: 'hr', role: 'HR' });
}

const departments = [{ id: 'engineering', name: 'Engineering' }, { id: 'finance', name: 'Finance' }];
const types = [{ id: 'housing', name: 'Housing', kind: 'Allowance' }, { id: 'loan', name: 'Loan repayment', kind: 'Deduction' }];
const employee = { id: 'employee-one', fullName: 'Alex Morgan', email: 'alex@example.test', jobTitle: 'Engineer',
  departmentId: 'engineering', departmentName: 'Engineering', hireDate: '2020-01-15', baseMonthlySalary: '9999999999999999.99', status: 'Active',
  payComponents: [{ payComponentTypeId: 'housing', payComponentTypeName: 'Housing', kind: 'Allowance', amount: '100.00' },
    { payComponentTypeId: 'loan', payComponentTypeName: 'Loan repayment', kind: 'Deduction', amount: '12.34' }] };

describe('Employee editing', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  async function setup() {
    TestBed.configureTestingModule({ providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()] });
    signInAsHr();
    const harness = await RouterTestingHarness.create('/employees/employee-one/edit');
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/departments').flush(departments);
    http.expectOne('/api/pay-component-types').flush(types);
    http.expectOne('/api/employees/employee-one').flush(employee);
    await harness.fixture.whenStable();
    const element = harness.routeNativeElement!;
    const field = (id: string) => element.querySelector<HTMLInputElement | HTMLSelectElement>('#' + id)!;
    const set = (id: string, value: string) => { field(id).value = value; field(id).dispatchEvent(new Event('input', { bubbles: true })); };
    const save = () => element.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    return { harness, http, element, field, set, save };
  }

  it('keeps edits and item amounts after field conflicts, validation errors and an unavailable employee', async () => {
    const { harness, http, element, field, set, save } = await setup();
    set('fullName', 'Edited Alex'); set('departmentId', 'finance'); set('amount-1', '20.25');
    await harness.fixture.whenStable();
    for (const status of [409, 400, 404, 500]) {
      save(); await harness.fixture.whenStable();
      const request = http.expectOne('/api/employees/employee-one');
      expect(request.request.method).toBe('PUT');
      request.flush({ errors: { email: [{ description: 'Email is reserved.' }], 'payComponents[1].amount': [{ description: 'Check amount.' }] } },
        { status, statusText: 'Test failure' });
      await harness.fixture.whenStable();
      expect(field('fullName').value).toBe('Edited Alex');
      expect(field('departmentId').value).toBe('finance');
      expect(field('amount-1').value).toBe('20.25');
      expect(field('baseMonthlySalary').value).toBe('9999999999999999.99');
      if (status === 400 || status === 409) {
        expect(element.querySelector('#email-error')?.textContent).toContain('Email is reserved.');
        expect(element.querySelector('#amount-1-error')?.textContent).toContain('Check amount.');
      }
      if (status === 404) expect(element.textContent).toContain('Employee was not found');
      expect(document.activeElement).toBe(element.querySelector('h1'));
    }
    element.querySelector<HTMLButtonElement>('[aria-label="Remove allowance 1"]')!.click();
    await harness.fixture.whenStable(); save(); await harness.fixture.whenStable();
    const request = http.expectOne('/api/employees/employee-one');
    expect(request.request.body.payComponents).toEqual([{ payComponentTypeId: 'loan', amount: '20.25' }]);
    request.flush({ ...employee, fullName: 'Edited Alex' });
    await harness.fixture.whenStable();
    expect(element.textContent).toContain('Employee updated');
  });

  it('shows missing employees without an empty editable form and retries a failed detail load', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()] });
    signInAsHr();
    const harness = await RouterTestingHarness.create('/employees/missing/edit');
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/departments').flush(departments); http.expectOne('/api/pay-component-types').flush(types);
    http.expectOne('/api/employees/missing').flush({}, { status: 404, statusText: 'Not found' });
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement?.textContent).toContain('Employee was not found');
    expect(harness.routeNativeElement?.querySelector('form')).toBeNull();
    await harness.navigateByUrl('/employees/employee-two/edit');
    http.expectOne('/api/departments').flush(departments); http.expectOne('/api/pay-component-types').flush(types);
    http.expectOne('/api/employees/employee-two').flush('private diagnostic', { status: 500, statusText: 'Error' });
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement?.textContent).not.toContain('private diagnostic');
    harness.routeNativeElement?.querySelector<HTMLButtonElement>('button')?.click();
    http.expectOne('/api/departments').flush(departments); http.expectOne('/api/pay-component-types').flush(types);
    http.expectOne('/api/employees/employee-two').flush({ ...employee, id: 'employee-two', fullName: 'Second employee' });
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement?.querySelector<HTMLInputElement>('#fullName')?.value).toBe('Second employee');
  });

  it('reloads when the edit route changes and returns to a fresh list', async () => {
    const { harness, http } = await setup();
    await harness.navigateByUrl('/employees/employee-two/edit');
    http.expectOne('/api/departments').flush(departments); http.expectOne('/api/pay-component-types').flush(types);
    http.expectOne('/api/employees/employee-two').flush({ ...employee, id: 'employee-two', fullName: 'Second employee', payComponents: [] });
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement?.querySelector<HTMLInputElement>('#fullName')?.value).toBe('Second employee');
    expect(harness.routeNativeElement?.querySelector('#amount-0')).toBeNull();
    await harness.navigateByUrl('/employees');
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush({ items: [employee], pageNumber: 1, pageCount: 1, hasPreviousPage: false, hasNextPage: false });
    await harness.fixture.whenStable();
    expect(harness.routeNativeElement?.querySelector('a[href="/employees/employee-one/edit"]')?.textContent).toBe('Edit');
  });

  it('populates the shared form and submits a complete PUT with changed department and mixed-kind items', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()] });
    signInAsHr();
    const harness = await RouterTestingHarness.create('/employees/employee-one/edit');
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/departments').flush(departments);
    http.expectOne('/api/pay-component-types').flush(types);
    http.expectOne('/api/employees/employee-one').flush(employee);
    await harness.fixture.whenStable();
    const element = harness.routeNativeElement!;
    const field = (id: string) => element.querySelector<HTMLInputElement | HTMLSelectElement>('#' + id)!;
    const set = (id: string, value: string) => { field(id).value = value; field(id).dispatchEvent(new Event('input', { bubbles: true })); };
    expect(element.querySelector('h1')?.textContent).toBe('Edit employee');
    expect(field('fullName').value).toBe('Alex Morgan');
    expect(field('departmentId').value).toBe('engineering');
    expect(field('baseMonthlySalary').value).toBe('9999999999999999.99');
    expect(field('type-0').value).toBe('housing');
    expect(field('type-1').value).toBe('loan');
    set('departmentId', 'finance'); set('status', 'Inactive'); set('amount-0', '0.00');
    await harness.fixture.whenStable();
    element.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await harness.fixture.whenStable();
    const request = http.expectOne('/api/employees/employee-one');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ fullName: 'Alex Morgan', email: 'alex@example.test', jobTitle: 'Engineer', departmentId: 'finance',
      hireDate: '2020-01-15', baseMonthlySalary: '9999999999999999.99', status: 'Inactive',
      payComponents: [{ payComponentTypeId: 'housing', amount: '0.00' }, { payComponentTypeId: 'loan', amount: '12.34' }] });
    request.flush({ ...employee, departmentId: 'finance', departmentName: 'Finance', status: 'Inactive' });
    await harness.fixture.whenStable();
    expect(element.textContent).toContain('Employee updated');
    expect(element.textContent).toContain('Finance');
  });
});
