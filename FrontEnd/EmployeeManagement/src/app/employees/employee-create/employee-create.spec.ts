import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { EmployeeCreate } from './employee-create';

const departments = [{ id: 'department-one', name: 'Engineering' }];
const types = [{ id: 'housing', name: 'Housing', kind: 'Allowance' }, { id: 'loan', name: 'Loan repayment', kind: 'Deduction' }];

describe('Employee creation', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());
  async function setup() {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    const fixture = TestBed.createComponent(EmployeeCreate);
    await fixture.whenStable();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/departments').flush(departments);
    http.expectOne('/api/pay-component-types').flush(types);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    function set(id: string, value: string) {
      const field = element.querySelector<HTMLInputElement | HTMLSelectElement>('#' + id)!;
      field.value = value;
      field.dispatchEvent(new Event('input', { bubbles: true }));
    }
    function fill() {
      set('fullName', 'Alex Morgan'); set('email', 'alex@example.test'); set('jobTitle', 'Engineer');
      set('departmentId', 'department-one'); set('hireDate', '2020-01-15'); set('baseMonthlySalary', '9999999999999999.99');
    }
    function save() { element.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true })); }
    return { fixture, http, element, set, fill, save };
  }

  it('returns focus to Add allowance after removing its only row', async () => {
    const { fixture, element } = await setup();
    const add = element.querySelector<HTMLButtonElement>('[data-testid="add-Allowance"]')!;
    add.click();
    await fixture.whenStable();
    const remove = element.querySelector<HTMLButtonElement>('[aria-label="Remove allowance 1"]')!;
    remove.focus();
    expect(document.activeElement).toBe(remove);
    remove.click();
    await fixture.whenStable();
    expect(element.querySelector('[aria-label="Remove allowance 1"]')).toBeNull();
    expect(document.activeElement).toBe(add);
  });

  it('recovers from a catalog failure without exposing server diagnostics', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    const fixture = TestBed.createComponent(EmployeeCreate); await fixture.whenStable();
    const http = TestBed.inject(HttpTestingController); const element = fixture.nativeElement as HTMLElement;
    const departmentRequest = http.expectOne('/api/departments'); http.expectOne('/api/pay-component-types');
    departmentRequest.flush('private catalog detail', { status: 500, statusText: 'Error' }); await fixture.whenStable();
    expect(element.textContent).toContain('could not be loaded'); expect(element.textContent).not.toContain('private catalog detail');
    element.querySelector<HTMLButtonElement>('button')!.click();
    http.expectOne('/api/departments').flush(departments); http.expectOne('/api/pay-component-types').flush(types); await fixture.whenStable();
    expect(element.querySelector('form')).not.toBeNull();
  });

  it('loads catalog choices, groups editors, sends one exact payload and shows saved catalog detail', async () => {
    const { fixture, http, element, set, fill, save } = await setup();
    fill();
    element.querySelector<HTMLButtonElement>('[data-testid="add-Allowance"]')!.click();
    element.querySelector<HTMLButtonElement>('[data-testid="add-Deduction"]')!.click();
    await fixture.whenStable();
    set('type-0', 'housing'); set('amount-0', '0'); set('type-1', 'loan'); set('amount-1', '12.34');
    await fixture.whenStable(); save(); await fixture.whenStable();
    const request = http.expectOne('/api/employees');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ fullName: 'Alex Morgan', email: 'alex@example.test', jobTitle: 'Engineer',
      departmentId: 'department-one', hireDate: '2020-01-15', baseMonthlySalary: '9999999999999999.99', status: 'Active',
      payComponents: [{ payComponentTypeId: 'housing', amount: '0' }, { payComponentTypeId: 'loan', amount: '12.34' }] });
    save(); http.expectNone('/api/employees');
    request.flush({ ...request.request.body, id: 'saved', departmentName: 'Engineering',
      payComponents: [{ payComponentTypeId: 'housing', payComponentTypeName: 'Housing', kind: 'Allowance', amount: '0.00' },
        { payComponentTypeId: 'loan', payComponentTypeName: 'Loan repayment', kind: 'Deduction', amount: '12.34' }] });
    await fixture.whenStable();
    expect(element.textContent).toContain('Employee created'); expect(element.textContent).toContain('9999999999999999.99');
    expect(element.textContent).toContain('Housing'); expect(element.textContent).toContain('0.00');
  });

  it('rejects required fields, future dates, duplicate types, precision, range and negative amounts before sending', async () => {
    const { fixture, http, element, set, fill, save } = await setup();
    save(); await fixture.whenStable(); http.expectNone('/api/employees');
    expect(element.querySelector('#fullName-error')?.textContent).toBeTruthy();
    fill(); element.querySelector<HTMLButtonElement>('[data-testid="add-Allowance"]')!.click();
    await fixture.whenStable(); set('type-0', 'housing');
    for (const amount of ['-0.01', '1.001', '10000000000000000', '1e3']) {
      set('amount-0', amount); save(); await fixture.whenStable(); http.expectNone('/api/employees');
      expect(element.querySelector('#amount-0-error')?.textContent).toBeTruthy();
    }
    set('amount-0', '0'); set('hireDate', '2999-01-01'); save(); await fixture.whenStable(); http.expectNone('/api/employees');
    expect(element.querySelector('#hireDate-error')?.textContent).toBeTruthy();
    set('hireDate', '2020-01-01'); element.querySelector<HTMLButtonElement>('[data-testid="add-Allowance"]')!.click();
    await fixture.whenStable(); set('type-1', 'housing'); set('amount-1', '1'); save(); await fixture.whenStable();
    http.expectNone('/api/employees'); expect(element.querySelector('#type-1-error')?.textContent).toBeTruthy();
  });

  it('shows field Problem Details, preserves input and allows retry with an empty component collection', async () => {
    const { fixture, http, element, fill, save } = await setup(); fill(); save(); await fixture.whenStable();
    http.expectOne('/api/employees').flush({ errors: { email: [{ code: 'Employee.EmailNotUnique', description: 'This email address is already in use.' }] } }, { status: 409, statusText: 'Conflict' });
    await fixture.whenStable();
    expect(element.querySelector('#email-error')?.textContent).toContain('already in use');
    expect(element.querySelector<HTMLInputElement>('#baseMonthlySalary')?.value).toBe('9999999999999999.99');
    save(); await fixture.whenStable(); const retry = http.expectOne('/api/employees');
    expect(retry.request.body.payComponents).toEqual([]);
    retry.flush('private server values', { status: 500, statusText: 'Error' }); await fixture.whenStable();
    expect(element.textContent).toContain('could not be saved'); expect(element.textContent).not.toContain('private server values');
  });
});
