import { Routes } from '@angular/router';
import {
  employeeResourceGuard,
  guestGuard,
  hrGuard
} from './core/guards/auth.guards';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./features/auth/login.component').then((m) => m.LoginComponent)
  },
  {
    path: 'employees',
    canActivate: [hrGuard],
    loadComponent: () =>
      import('./features/employees/employee-directory.component').then(
        (m) => m.EmployeeDirectoryComponent
      )
  },
  {
    path: 'analytics',
    canActivate: [hrGuard],
    loadComponent: () =>
      import('./features/analytics/analytics-dashboard.component').then(
        (m) => m.AnalyticsDashboardComponent
      )
  },
  {
    path: 'payroll-runs',
    canActivate: [hrGuard],
    loadComponent: () =>
      import('./features/payroll-runs/payroll-runs.component').then(
        (m) => m.PayrollRunsComponent
      )
  },
  {
    path: 'settings',
    canActivate: [hrGuard],
    loadComponent: () =>
      import('./features/settings/settings-audit.component').then(
        (m) => m.SettingsAuditComponent
      )
  },
  {
    path: 'employees/:id/payslip',
    canActivate: [employeeResourceGuard],
    loadComponent: () =>
      import('./features/payslip/payslip-view.component').then(
        (m) => m.PayslipViewComponent
      )
  },
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'login'
  },
  {
    path: '**',
    redirectTo: 'login'
  }
];
