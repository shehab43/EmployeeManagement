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
@Service()
export class EmployeeApi {
  private readonly http = inject(HttpClient);
  private readonly url = inject(EMPLOYEE_API_URL);
  list(pageNumber: number, search: string): Observable<EmployeePage> {
    let params = new HttpParams().set('pageNumber', pageNumber).set('pageSize', 20);
    if (search.trim()) params = params.set('search', search.trim());
    return this.http.get<EmployeePage>(this.url, { params });
  }
}
