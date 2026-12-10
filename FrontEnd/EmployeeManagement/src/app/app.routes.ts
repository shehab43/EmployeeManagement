import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'employees' },
  { path: 'employees', title: 'Employees', loadComponent: () => import('./employees/employee-list/employee-list').then(module => module.EmployeeList) },
];
