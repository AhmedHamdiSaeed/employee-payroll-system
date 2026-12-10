import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { ToastService } from '../services/toast.service';

export const authGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (authService.isAuthenticated()) {
    return true;
  }

  return router.createUrlTree(['/login']);
};

export const guestGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isAuthenticated()) {
    return true;
  }

  return router.createUrlTree(authService.getDefaultRoute());
};

export const hrGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const toast = inject(ToastService);

  if (!authService.isAuthenticated()) {
    return router.createUrlTree(['/login']);
  }

  if (authService.isHr()) {
    return true;
  }

  toast.warning('Access Restricted', 'Only HR administrators can access this page.');
  return router.createUrlTree(authService.getDefaultRoute());
};

export const staffGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const toast = inject(ToastService);

  if (!authService.isAuthenticated()) {
    return router.createUrlTree(['/login']);
  }

  if (authService.isStaff()) {
    return true;
  }

  toast.warning('Access Restricted', 'This section is restricted to HR and management roles.');
  return router.createUrlTree(authService.getDefaultRoute());
};

export const payrollOperatorGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const toast = inject(ToastService);

  if (!authService.isAuthenticated()) {
    return router.createUrlTree(['/login']);
  }

  if (authService.isPayrollOperator() || authService.isPayrollApprover()) {
    return true;
  }

  toast.warning('Access Restricted', 'Restricted to HR, Payroll Clerk, or Finance Approver.');
  return router.createUrlTree(authService.getDefaultRoute());
};

export const employeeResourceGuard: CanActivateFn = (route) => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const toast = inject(ToastService);

  if (!authService.isAuthenticated()) {
    return router.createUrlTree(['/login']);
  }

  if (authService.isHr() || authService.isPayrollOperator() || authService.isPayrollApprover()) {
    return true;
  }

  const targetId = route.paramMap.get('id');
  const ownId = authService.employeeId();
  if (ownId && targetId === ownId) {
    return true;
  }

  toast.warning('Access Restricted', 'You can only view your own payslip.');
  return router.createUrlTree(authService.getDefaultRoute());
};
