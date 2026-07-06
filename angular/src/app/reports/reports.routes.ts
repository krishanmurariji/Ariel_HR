import { Routes } from '@angular/router';
import { authGuard, permissionGuard } from '@abp/ng.core';
import { ReportsComponent } from './reports.component';

export const REPORTS_ROUTES: Routes = [
  { path: '', redirectTo: 'attendance', pathMatch: 'full' },
  // overview and headcount routes removed — no longer in the permission hierarchy
  {
    path: 'attendance',
    component: ReportsComponent,
    canActivate: [authGuard, permissionGuard],
    data: { category: 'attendance', report: 'attendance-summary', requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Reports.Attendance' },
  },
  {
    path: 'leaves',
    component: ReportsComponent,
    canActivate: [authGuard, permissionGuard],
    data: { category: 'leaves', report: 'leave-summary', requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Reports.Leave' },
  },
  {
    path: 'payroll',
    component: ReportsComponent,
    canActivate: [authGuard, permissionGuard],
    data: { category: 'payroll', report: 'payroll', requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Reports.Payroll' },
  },
];
