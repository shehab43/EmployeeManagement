import { HttpClient, HttpParams } from '@angular/common/http';
import { InjectionToken, Service, inject } from '@angular/core';
import { Observable } from 'rxjs';

export interface EmployeeSummary {
  readonly id: string;
  readonly fullName: string;
  readonly email: string;
  readonly jobTitle: string;
  readonly departmentId: string;
  readonly departmentName: string;
  readonly hireDate: string;
  readonly baseMonthlySalary: string;
  readonly status: 'Active' | 'Inactive';
}
export interface EmployeePage {
  readonly items: readonly EmployeeSummary[];
  readonly pageNumber: number;
  readonly pageCount: number;
  readonly hasPreviousPage: boolean;
  readonly hasNextPage: boolean;
}
export const EMPLOYEE_API_URL = new InjectionToken<string>('Employee API URL', {
  providedIn: 'root', factory: () => '/api/employees',
});
export interface DepartmentOption { readonly id: string; readonly name: string; }
export type PayComponentKind = 'Allowance' | 'Deduction';
export interface PayComponentTypeOption extends DepartmentOption { readonly kind: PayComponentKind; }
export interface PayComponentInput { readonly payComponentTypeId: string; readonly amount: string; }
export interface EmployeeWrite {
  readonly fullName: string; readonly email: string; readonly jobTitle: string; readonly departmentId: string;
  readonly hireDate: string; readonly baseMonthlySalary: string; readonly status: 'Active' | 'Inactive';
  readonly payComponents: readonly PayComponentInput[];
}
export interface EmployeeDetail extends EmployeeSummary {
  readonly payComponents: readonly (PayComponentInput & { readonly payComponentTypeName: string; readonly kind: PayComponentKind })[];
}
export interface PayslipItem {
  readonly payComponentTypeId: string;
  readonly payComponentTypeName: string;
  readonly amount: string;
}
export interface EmployeePayslipResult {
  readonly employeeId: string; readonly fullName: string; readonly month: string;
  readonly baseMonthlySalary: string; readonly allowances: readonly PayslipItem[]; readonly deductions: readonly PayslipItem[];
  readonly totalAllowances: string; readonly grossPay: string; readonly incomeTax: string;
  readonly socialInsurance: string; readonly totalOtherDeductions: string; readonly netPay: string;
}
@Service()
export class EmployeeApi {
  private readonly http = inject(HttpClient);
  private readonly url = inject(EMPLOYEE_API_URL);
  departments(): Observable<readonly DepartmentOption[]> {
    return this.http.get<readonly DepartmentOption[]>(this.url.replace(/\/employees\/?$/, '/departments'));
  }
  componentTypes(): Observable<readonly PayComponentTypeOption[]> {
    return this.http.get<readonly PayComponentTypeOption[]>(this.url.replace(/\/employees\/?$/, '/pay-component-types'));
  }
  create(employee: EmployeeWrite): Observable<EmployeeDetail> { return this.http.post<EmployeeDetail>(this.url, employee); }
  update(id: string, employee: EmployeeWrite): Observable<EmployeeDetail> {
    return this.http.put<EmployeeDetail>(this.url + '/' + encodeURIComponent(id), employee);
  }
  detail(id: string): Observable<EmployeeDetail> { return this.http.get<EmployeeDetail>(this.url + '/' + encodeURIComponent(id)); }
  payslip(id: string, month: string): Observable<EmployeePayslipResult> {
    return this.http.get<EmployeePayslipResult>(this.url + '/' + encodeURIComponent(id) + '/payslip', {
      params: new HttpParams().set('month', month),
    });
  }
  delete(id: string): Observable<void> { return this.http.delete<void>(this.url + '/' + encodeURIComponent(id)); }
  list(pageNumber: number, search: string): Observable<EmployeePage> {
    let params = new HttpParams().set('pageNumber', pageNumber).set('pageSize', 20);
    if (search.trim()) params = params.set('search', search.trim());
    return this.http.get<EmployeePage>(this.url, { params });
  }
}
