import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth';

export const hrGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (!auth.token()) return router.parseUrl('/login');
  return auth.role() === 'HR' ? true : router.parseUrl(`/employees/${auth.employeeId()}/payslip`);
};

export const payslipGuard: CanActivateFn = route => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (!auth.token()) return router.parseUrl('/login');
  if (auth.role() === 'HR' || route.paramMap.get('id') === auth.employeeId()) return true;
  auth.accessDenied.set(true);
  return router.parseUrl(`/employees/${auth.employeeId()}/payslip`);
};
