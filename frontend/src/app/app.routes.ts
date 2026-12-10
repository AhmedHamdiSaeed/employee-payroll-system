import { Routes } from '@angular/router';
import {
  authGuard,
  employeeResourceGuard,
  guestGuard,
  hrGuard,
  payrollOperatorGuard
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
    path: 'import',
    canActivate: [payrollOperatorGuard],
    loadComponent: () =>
      import('./features/import/bulk-import.component').then((m) => m.BulkImportComponent)
  },
  {
    path: 'leaves',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/leaves/leaves-holidays.component').then(
        (m) => m.LeavesHolidaysComponent
      )
  },
  {
    path: 'organization',
    canActivate: [hrGuard],
    loadComponent: () =>
      import('./features/organization/organization.component').then(
        (m) => m.OrganizationComponent
      )
  },
  {
    path: 'loans',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/loans/loans.component').then((m) => m.LoansComponent)
  },
  {
    path: 'assets-docs',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/assets/assets-documents.component').then(
        (m) => m.AssetsDocumentsComponent
      )
  },
  {
    path: 'analytics',
    canActivate: [payrollOperatorGuard],
    loadComponent: () =>
      import('./features/analytics/analytics-dashboard.component').then(
        (m) => m.AnalyticsDashboardComponent
      )
  },
  {
    path: 'payroll-runs',
    canActivate: [payrollOperatorGuard],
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
