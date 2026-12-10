import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { EmployeeList } from './employee-list';

describe('Employee browsing', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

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
