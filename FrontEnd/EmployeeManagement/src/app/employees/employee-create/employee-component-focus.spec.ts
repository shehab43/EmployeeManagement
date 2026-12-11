import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { AuthService } from '../../auth/auth';
import type { PayComponentKind } from '../employee-api';

const kinds: PayComponentKind[] = ['Allowance', 'Deduction'];
const departments = [{ id: 'engineering', name: 'Engineering' }];
const types = kinds.flatMap(kind => [1, 2, 3].map(index => ({ id: `${kind}-${index}`, name: `${kind} ${index}`, kind })));

describe('Shared employee form removal focus', () => {
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  for (const edit of [false, true]) {
    for (const kind of kinds) {
      for (const position of ['only', 'first', 'middle', 'last'] as const) {
        it(`${edit ? 'edit' : 'create'}: focuses the same ${kind} section after removing its ${position} row`, async () => {
          TestBed.configureTestingModule({ providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()] });
          TestBed.inject(AuthService).accept({ accessToken: 'test-token', expiresAt: new Date(Date.now() + 60_000).toISOString(), employeeId: 'hr', role: 'HR' });
          const harness = await RouterTestingHarness.create(edit ? '/employees/employee-one/edit' : '/employees/new');
          const http = TestBed.inject(HttpTestingController);
          const count = position === 'only' ? 1 : 3;
          // Interleave kinds so global input indexes differ from positions within each section.
          const items = Array.from({ length: count }, (_, index) => kinds.map((itemKind, offset) => ({
            payComponentTypeId: `${itemKind}-${index + 1}`, payComponentTypeName: `${itemKind} ${index + 1}`,
            kind: itemKind, amount: `${(index + 1) * 10 + offset + 1}.00`,
          }))).flat();
          http.expectOne('/api/departments').flush(departments);
          http.expectOne('/api/pay-component-types').flush(types);
          if (edit) http.expectOne('/api/employees/employee-one').flush({
            id: 'employee-one', fullName: 'Alex Morgan', email: 'alex@example.test', jobTitle: 'Engineer',
            departmentId: 'engineering', departmentName: 'Engineering', hireDate: '2020-01-15',
            baseMonthlySalary: '10000.00', status: 'Active', payComponents: items,
          });
          await harness.fixture.whenStable();
          const element = harness.routeNativeElement!;
          if (!edit) {
            for (const [index, item] of items.entries()) {
              element.querySelector<HTMLButtonElement>(`[data-testid="add-${item.kind}"]`)!.click();
              await harness.fixture.whenStable();
              const type = element.querySelector<HTMLSelectElement>(`#type-${index}`)!;
              type.value = item.payComponentTypeId;
              type.dispatchEvent(new Event('input', { bubbles: true }));
              const amount = element.querySelector<HTMLInputElement>(`#amount-${index}`)!;
              amount.value = item.amount;
              amount.dispatchEvent(new Event('input', { bubbles: true }));
            }
            await harness.fixture.whenStable();
          }
          const section = (itemKind: PayComponentKind) => element.querySelector(`[data-testid="add-${itemKind}"]`)!.closest('fieldset')!;
          const amounts = (itemKind: PayComponentKind) => Array.from(section(itemKind).querySelectorAll('input')).map(input => input.value);
          const originalAmounts = kind === 'Allowance' ? ['11.00', '21.00', '31.00'] : ['12.00', '22.00', '32.00'];
          const otherKind = kind === 'Allowance' ? 'Deduction' : 'Allowance';
          const otherAmounts = amounts(otherKind);
          const index = position === 'middle' ? 1 : position === 'last' ? 2 : 0;
          const remove = element.querySelector<HTMLButtonElement>(`[aria-label="Remove ${kind.toLowerCase()} ${index + 1}"]`)!;
          remove.focus();
          expect(document.activeElement).toBe(remove);
          remove.click();
          await harness.fixture.whenStable();
          const expectedAmounts = originalAmounts.slice(0, count).filter((_, row) => row !== index);
          expect(amounts(kind)).toEqual(expectedAmounts);
          expect(amounts(otherKind)).toEqual(otherAmounts);
          const target = position === 'only' ? section(kind).querySelector('button')
            : section(kind).querySelectorAll('select')[position === 'last' ? 1 : index];
          expect(target).not.toBeNull();
          expect(document.activeElement).toBe(target);
          http.expectNone(request => request.method === 'POST' || request.method === 'PUT');
        });
      }
    }
  }
});
