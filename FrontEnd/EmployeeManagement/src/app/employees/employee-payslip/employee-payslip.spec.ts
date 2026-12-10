import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { BehaviorSubject } from 'rxjs';
import { EmployeePayslip } from './employee-payslip';

const payslip = {
  employeeId: 'employee-one', fullName: 'Alex Morgan', month: '2026-12', baseMonthlySalary: '10000.00',
  allowances: [{ payComponentTypeId: 'transport', payComponentTypeName: 'Transport', amount: '1000.00' },
    { payComponentTypeId: 'housing', payComponentTypeName: 'Housing', amount: '500.00' }],
  deductions: [{ payComponentTypeId: 'loan', payComponentTypeName: 'Loan repayment', amount: '100.00' }],
  totalAllowances: '1500.00', grossPay: '11500.00', incomeTax: '800.00', socialInsurance: '500.00',
  totalOtherDeductions: '100.00', netPay: '10100.00',
};

describe('Employee payslip', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());
  async function setup() {
    const params = new BehaviorSubject(convertToParamMap({ id: 'employee-one' }));
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]),
      { provide: ActivatedRoute, useValue: { paramMap: params } }] });
    const fixture = TestBed.createComponent(EmployeePayslip);
    await fixture.whenStable();
    const http = TestBed.inject(HttpTestingController);
    const element = fixture.nativeElement as HTMLElement;
    const month = element.querySelector<HTMLInputElement>('#month')!;
    function setMonth(value: string) { month.value = value; month.dispatchEvent(new Event('input', { bubbles: true })); }
    function submit() { element.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true })); }
    return { params, fixture, http, element, month, setMonth, submit };
  }

  it('requests the explicit month and displays every server item and total unchanged', async () => {
    const { fixture, http, element, setMonth, submit } = await setup();
    http.expectNone(request => request.url.endsWith('/payslip'));
    setMonth('2026-12'); submit(); await fixture.whenStable();
    const request = http.expectOne('/api/employees/employee-one/payslip?month=2026-12');
    expect(request.request.method).toBe('GET');
    expect(element.textContent).toContain('Calculating');
    request.flush(payslip); await fixture.whenStable();
    expect(element.querySelector('[aria-label="Allowances"]')?.textContent).toContain('Transport');
    expect(element.querySelector('[aria-label="Allowances"]')?.textContent).toContain('Housing');
    expect(element.querySelector('[aria-label="Other deductions"]')?.textContent).toContain('Loan repayment');
    for (const value of ['10000.00', '1000.00', '500.00', '100.00', '1500.00', '11500.00', '800.00', '10100.00']) {
      expect(element.textContent).toContain(value);
    }
    expect(element.textContent?.match(/Income tax/g)).toHaveLength(1);
    expect(element.textContent?.match(/Social insurance/g)).toHaveLength(1);
    expect(element.textContent).toContain('current employee data');
    expect(element.textContent).toContain('not a finalized payroll record');
  });

  it('clears displayed results and cancels pending results when month or employee changes', async () => {
    const { fixture, http, element, params, setMonth, submit } = await setup();
    setMonth('2026-12'); submit();
    http.expectOne('/api/employees/employee-one/payslip?month=2026-12').flush(payslip);
    await fixture.whenStable(); expect(element.textContent).toContain('10100.00');
    setMonth('2026-11'); await fixture.whenStable();
    expect(element.textContent).not.toContain('10100.00');
    submit(); const old = http.expectOne('/api/employees/employee-one/payslip?month=2026-11');
    setMonth('2026-10'); expect(old.cancelled).toBe(true);
    submit(); const pending = http.expectOne('/api/employees/employee-one/payslip?month=2026-10');
    params.next(convertToParamMap({ id: 'employee-two' })); await fixture.whenStable();
    expect(pending.cancelled).toBe(true); expect(element.textContent).not.toContain('10100.00');
    submit(); http.expectOne('/api/employees/employee-two/payslip?month=2026-10').flush({ ...payslip, employeeId: 'employee-two', fullName: 'Another employee' });
    await fixture.whenStable(); expect(element.textContent).toContain('Another employee');
  });

  it.each([
    [409, 'Employee.Inactive', 'currently inactive'],
    [409, 'Employee.NotYetHired', 'hire month or a later month'],
    [404, 'Employee.NotFound', 'Employee was not found'],
    [400, 'Payslip.MonthInvalid', 'valid payroll month'],
    [500, 'Server.Unexpected', 'could not be calculated'],
    [0, '', 'could not be calculated'],
  ])('shows safe recoverable errors for HTTP %s / %s', async (status, code, expected) => {
    const { fixture, http, element, setMonth, submit } = await setup();
    setMonth('2026-12'); submit();
    const first = http.expectOne('/api/employees/employee-one/payslip?month=2026-12');
    if (status === 0) first.error(new ProgressEvent('error'));
    else first.flush({ code, detail: 'private internal diagnostic' }, { status, statusText: 'Error' });
    await fixture.whenStable();
    expect(element.querySelector('[aria-labelledby="payslip-heading"] [role="alert"]')?.textContent).toContain(expected);
    expect(element.textContent).not.toContain('private internal diagnostic');
    expect(element.textContent).not.toContain('10100.00');
    submit(); http.expectOne('/api/employees/employee-one/payslip?month=2026-12').flush(payslip);
    await fixture.whenStable(); expect(element.textContent).toContain('10100.00');
  });

  it('rejects missing/invalid month with an associated focused field and makes no request', async () => {
    const { fixture, http, element, month, setMonth, submit } = await setup();
    for (const value of ['', '0000-01', '2026-13']) {
      setMonth(value); submit(); await fixture.whenStable();
      expect(month.getAttribute('aria-invalid')).toBe('true');
      expect(month.getAttribute('aria-describedby')).toContain('month-error');
      expect(element.querySelector('#month-error')?.textContent).toContain('Select a valid month');
      expect(document.activeElement).toBe(month);
      http.expectNone(request => request.url.endsWith('/payslip'));
    }
  });

  it('keeps large monetary strings exact and handles empty component groups', async () => {
    const { fixture, http, element, setMonth, submit } = await setup();
    setMonth('9999-12'); submit();
    http.expectOne('/api/employees/employee-one/payslip?month=9999-12').flush({ ...payslip,
      baseMonthlySalary: '9999999999999999.99', allowances: [], deductions: [], netPay: '-0.01' });
    await fixture.whenStable();
    expect(element.textContent).toContain('9999999999999999.99'); expect(element.textContent).toContain('-0.01');
    expect(element.textContent).toContain('No allowance items.'); expect(element.textContent).toContain('No other deduction items.');
  });
});
