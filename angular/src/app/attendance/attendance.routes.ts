import { Routes } from '@angular/router';
import { authGuard, permissionGuard } from '@abp/ng.core';
import { AttendanceListComponent } from './attendance.component';

export const ATTENDANCE_ROUTES: Routes = [
  { path: '', redirectTo: 'logs', pathMatch: 'full' },

  // ── Self-service ─────────────────────────────────────────────────────────
  {
    path: 'logs',
    component: AttendanceListComponent,
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Me.Attendance' },
  },

  {
    path: 'leave',
    children: [
      { path: '', redirectTo: 'apply', pathMatch: 'full' },
      {
        path: 'apply',
        loadComponent: () => import('../leaves/leave-apply.component').then(m => m.LeaveApplyComponent),
        canActivate: [authGuard, permissionGuard],
        data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Me.Leaves' },
      },
      {
        // Inbox — Leave Requests (user's own requests)
        path: 'requests',
        loadComponent: () => import('../leaves/leave-requests.component').then(m => m.LeaveRequestsComponent),
        canActivate: [authGuard, permissionGuard],
        data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Inbox.LeaveRequests' },
      },
      {
        // Setup — Leave Balances (admin)
        path: 'balances',
        loadComponent: () => import('../leaves/leave-balances.component').then(m => m.LeaveBalancesComponent),
        canActivate: [authGuard, permissionGuard],
        data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.LeaveBalance' },
      },
    ],
  },

  {
    // Setup — Holidays (admin)
    path: 'holiday',
    loadComponent: () => import('../holidays/holiday.component').then(m => m.HolidayComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.Holidays' },
  },

  {
    // Inbox — Regularization (self-service)
    path: 'regularization',
    loadComponent: () => import('./regularization-request.component').then(m => m.RegularizationRequestComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Inbox.Regularization' },
  },

  {
    // Me — Pay Slip (self-service)
    path: 'my-payslip',
    loadComponent: () => import('./my-payslip.component').then(m => m.MyPayslipComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Me.Payslip' },
  },
];
