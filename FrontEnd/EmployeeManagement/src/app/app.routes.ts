import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'employees' },
  { path: 'employees/new', title: 'Create employee', loadComponent: () => import('./employees/employee-create/employee-create').then(module => module.EmployeeCreate) },
  { path: 'employees/:id/payslip', title: 'Monthly payslip', loadComponent: () => import('./employees/employee-payslip/employee-payslip').then(module => module.EmployeePayslip) },
  { path: 'employees/:id/edit', title: 'Edit employee', loadComponent: () => import('./employees/employee-create/employee-create').then(module => module.EmployeeCreate) },
  { path: 'employees', title: 'Employees', loadComponent: () => import('./employees/employee-list/employee-list').then(module => module.EmployeeList) },
];
