import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { EmployeeList } from './employee-list';

describe('Employee browsing', () => {
  afterEach(() => vi.restoreAllMocks());
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('keeps a failed deletion visible, allows retry and recovers from refresh failure', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    const fixture = TestBed.createComponent(EmployeeList);
    await fixture.whenStable();
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    const employee = { id: 'one', fullName: 'Alice Smith', email: 'alice@example.test', jobTitle: 'Engineer',
      departmentId: 'department', departmentName: 'Engineering', hireDate: '2020-01-01', baseMonthlySalary: '100.00', status: 'Active' };
    const page = { items: [employee], pageNumber: 1, pageCount: 1, hasPreviousPage: false, hasNextPage: false };
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush(page);
    await fixture.whenStable();
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    element.querySelector<HTMLButtonElement>('[data-testid="delete"]')!.click();
    http.expectOne({ method: 'DELETE', url: '/api/employees/one' }).flush('sensitive database error', { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    expect(element.querySelector('[role="alert"]')!.textContent).toContain('could not be deleted');
    expect(element.textContent).not.toContain('sensitive database error');
    expect(element.textContent).toContain('Alice Smith');
    const button = element.querySelector<HTMLButtonElement>('[data-testid="delete"]')!;
    expect(button.disabled).toBe(false);
    expect(document.activeElement).toBe(element.querySelector('h2'));
    http.expectNone(request => request.method === 'GET');
    button.click();
    http.expectOne({ method: 'DELETE', url: '/api/employees/one' }).flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush('refresh failure', { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    expect(element.textContent).toContain('Employee deleted');
    expect(element.querySelector('[role="alert"]')!.textContent).toContain('could not be loaded');
    Array.from(element.querySelectorAll('button')).find(button => button.textContent === 'Try again')!.click();
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush({ ...page, items: [], pageCount: 0 });
    await fixture.whenStable();
    expect(element.querySelector('[role="alert"]')).toBeNull();
    expect(element.textContent).toContain('No employees found');
  });

  it('refreshes the searched page and steps back when its last employee was deleted', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    const fixture = TestBed.createComponent(EmployeeList);
    await fixture.whenStable();
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    const employee = { id: 'last', fullName: 'Alice Last', email: 'last@example.test', jobTitle: 'Engineer',
      departmentId: 'department', departmentName: 'Engineering', hireDate: '2020-01-01', baseMonthlySalary: '100.00', status: 'Active' };
    const first = { items: [employee], pageNumber: 1, pageCount: 2, hasPreviousPage: false, hasNextPage: true };
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush(first);
    await fixture.whenStable();
    element.querySelector<HTMLInputElement>('input')!.value = 'Alice';
    element.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    http.expectOne('/api/employees?pageNumber=1&pageSize=20&search=Alice').flush(first);
    await fixture.whenStable();
    element.querySelector<HTMLButtonElement>('[data-testid="next"]')!.click();
    http.expectOne('/api/employees?pageNumber=2&pageSize=20&search=Alice').flush({ ...first, pageNumber: 2, hasPreviousPage: true, hasNextPage: false });
    await fixture.whenStable();
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    element.querySelector<HTMLButtonElement>('[data-testid="delete"]')!.click();
    http.expectOne({ method: 'DELETE', url: '/api/employees/last' }).flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/employees?pageNumber=2&pageSize=20&search=Alice').flush({ ...first, items: [], pageNumber: 2, pageCount: 1, hasPreviousPage: true, hasNextPage: false });
    await fixture.whenStable();
    http.expectOne('/api/employees?pageNumber=1&pageSize=20&search=Alice').flush({ ...first, items: [{ ...employee, id: 'remaining', fullName: 'Alice Remaining' }], pageCount: 1, hasNextPage: false });
    await fixture.whenStable();
    expect(element.textContent).toContain('Alice Remaining');
    expect(element.textContent).toContain('Page 1 of 1');
    expect(element.querySelector<HTMLButtonElement>('[data-testid="previous"]')!.disabled).toBe(true);
    expect(document.activeElement).toBe(element.querySelector('h2'));
  });

  it('confirms deletion, leaves a cancelled employee intact and refreshes after 204', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    const fixture = TestBed.createComponent(EmployeeList);
    await fixture.whenStable();
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    const employee = { id: 'one', fullName: 'Alice Smith', email: 'alice@example.test', jobTitle: 'Engineer',
      departmentId: 'department', departmentName: 'Engineering', hireDate: '2020-01-01', baseMonthlySalary: '100.00', status: 'Active' };
    const page = { items: [employee], pageNumber: 1, pageCount: 1, hasPreviousPage: false, hasNextPage: false };
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush(page);
    await fixture.whenStable();
    const confirm = vi.spyOn(window, 'confirm').mockReturnValueOnce(false).mockReturnValueOnce(true);
    const button = element.querySelector<HTMLButtonElement>('[data-testid="delete"]')!;
    expect(button).not.toBeNull();
    button.focus();
    button.click();
    expect(confirm).toHaveBeenCalledWith(expect.stringContaining('Alice Smith'));
    http.expectNone(request => request.method === 'DELETE');
    expect(document.activeElement).toBe(button);
    button.click();
    await fixture.whenStable();
    expect(button.disabled).toBe(true);
    expect(element.textContent).toContain('Deleting employee');
    http.expectOne({ method: 'DELETE', url: '/api/employees/one' }).flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush({ ...page, items: [], pageCount: 0 });
    await fixture.whenStable();
    expect(element.textContent).not.toContain('Alice Smith');
    expect(element.textContent).toContain('Employee deleted');
    expect(element.textContent).toContain('No employees found');
    expect(document.activeElement).toBe(element.querySelector('h2'));
  });

  it('shows loading then every required field and preserves a large monetary string', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    const fixture = TestBed.createComponent(EmployeeList);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Loading employees');
    TestBed.inject(HttpTestingController).expectOne('/api/employees?pageNumber=1&pageSize=20').flush({
      items: [{ id: 'one', fullName: 'Alice Smith', email: 'alice@example.test', jobTitle: 'Engineer',
        departmentId: '20000000-0000-0000-0000-000000000001', departmentName: 'Engineering', hireDate: '2020-01-01', baseMonthlySalary: '9999999999999999.99', status: 'Active' }],
      pageNumber: 1, pageCount: 1, hasPreviousPage: false, hasNextPage: false,
    });
    await fixture.whenStable();
    for (const text of ['Alice Smith', 'alice@example.test', 'Engineer', 'Engineering', '2020-01-01',
      '9999999999999999.99', 'Active']) expect(element.textContent).toContain(text);
    expect(element.querySelector<HTMLButtonElement>('[data-testid="previous"]')?.disabled).toBe(true);
    expect(element.querySelector<HTMLButtonElement>('[data-testid="next"]')?.disabled).toBe(true);
  });

  it('searches from page one, navigates both ways and moves focus to the results', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    const fixture = TestBed.createComponent(EmployeeList);
    await fixture.whenStable();
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    const first = { items: [], pageNumber: 1, pageCount: 2, hasPreviousPage: false, hasNextPage: true };
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush(first);
    await fixture.whenStable();
    element.querySelector<HTMLButtonElement>('[data-testid="next"]')!.click();
    http.expectOne('/api/employees?pageNumber=2&pageSize=20').flush({ ...first,
      pageNumber: 2, hasPreviousPage: true, hasNextPage: false });
    await fixture.whenStable();
    expect(element.querySelector('h2')).toBe(document.activeElement);
    element.querySelector<HTMLButtonElement>('[data-testid="previous"]')!.click();
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush(first);
    await fixture.whenStable();
    const search = element.querySelector<HTMLInputElement>('input')!;
    search.value = '  Alice  ';
    element.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    http.expectOne('/api/employees?pageNumber=1&pageSize=20&search=Alice').flush({ ...first, pageCount: 0, hasNextPage: false });
    await fixture.whenStable();
    expect(element.textContent).toContain('No employees found');
  });

  it('shows a safe failure, retries and recovers without a dead request stream', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    const fixture = TestBed.createComponent(EmployeeList);
    await fixture.whenStable();
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush('internal database detail', { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('could not be loaded');
    expect(element.textContent).not.toContain('internal database detail');
    Array.from(element.querySelectorAll('button')).find(button => button.textContent === 'Try again')!.click();
    http.expectOne('/api/employees?pageNumber=1&pageSize=20').flush({
      items: [], pageNumber: 1, pageCount: 0, hasPreviousPage: false, hasNextPage: false,
    });
    await fixture.whenStable();
    expect(element.querySelector('[role="alert"]')).toBeNull();
    expect(element.textContent).toContain('No employees found');
  });
});
