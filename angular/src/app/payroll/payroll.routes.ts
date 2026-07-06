import { Routes } from '@angular/router';
import { authGuard, permissionGuard } from '@abp/ng.core';

export const PAYROLL_ROUTES: Routes = [
  { path: '', redirectTo: 'runs', pathMatch: 'full' },
  {
    path: 'runs',
    loadComponent: () => import('./payroll-runs.component').then(m => m.PayrollRunsComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Payroll.Runs' },
  },
  {
    path: 'structures',
    loadComponent: () => import('./salary-structures.component').then(m => m.SalaryStructuresComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Payroll.SalaryStructure' },
  },
];
