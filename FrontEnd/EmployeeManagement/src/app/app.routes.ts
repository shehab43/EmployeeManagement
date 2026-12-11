import { Routes } from '@angular/router';
import { hrGuard, payslipGuard } from './auth/auth-guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'employees' },
  { path: 'login', title: 'Sign in', loadComponent: () => import('./auth/login').then(module => module.Login) },
  { path: 'employees/new', title: 'Create employee', canActivate: [hrGuard], loadComponent: () => import('./employees/employee-create/employee-create').then(module => module.EmployeeCreate) },
  { path: 'employees/:id/payslip', title: 'Monthly payslip', canActivate: [payslipGuard], loadComponent: () => import('./employees/employee-payslip/employee-payslip').then(module => module.EmployeePayslip) },
  { path: 'employees/:id/edit', title: 'Edit employee', canActivate: [hrGuard], loadComponent: () => import('./employees/employee-create/employee-create').then(module => module.EmployeeCreate) },
  { path: 'employees', title: 'Employees', canActivate: [hrGuard], loadComponent: () => import('./employees/employee-list/employee-list').then(module => module.EmployeeList) },
];
