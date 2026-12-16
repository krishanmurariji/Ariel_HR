import { Routes } from '@angular/router';
import { authGuard, permissionGuard } from '@abp/ng.core';

export const APP_ROUTES: Routes = [
  { path: '', redirectTo: '/dashboard', pathMatch: 'full' },

  {
    path: 'home',
    loadComponent: () => import('./home/home.component').then(m => m.HomeComponent),
    canActivate: [authGuard],
  },

  {
    path: 'dashboard',
    loadComponent: () =>
      import('./dashboard/smart-dashboard.component').then(m => m.SmartDashboardComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Host || HR.Dashboard.Tenant' },
  },
  {
    path: 'reporting-hierarchy',
    loadComponent: () =>
      import('./reporting-hierarchy/reporting-hierarchy.component')
        .then(m => m.ReportingHierarchyComponent),
    canActivate: [authGuard, permissionGuard],
    data: {
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.ReportingHierarchy'
    },
  },
  {
    // Self-service "View Profile" — any authenticated user can see their own data,
    // same as the backend's MyProfileAppService (no extra permission required).
    path: 'my-profile',
    loadComponent: () =>
      import('./my-profile/my-profile.component').then(m => m.MyProfileComponent),
    canActivate: [authGuard],
  },
  // ── RECRUITMENT (HR admin — tenant only) ──────────────────────────────────
  {
    path: 'recruitment',
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Recruitment' },
    loadChildren: () =>
      import('./job-openings/job-openings.routes').then(m => m.RECRUITMENT_ROUTES),
  },

  // ── ATTENDANCE (self-service + admin — tenant only, children carry own guards)
  {
    path: 'attendance',
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant' },
    loadChildren: () =>
      import('./attendance/attendance.routes').then(m => m.ATTENDANCE_ROUTES),
  },

  // ── PAYROLL (HR admin — tenant only) ──────────────────────────────────────
  {
    path: 'payroll',
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Payroll' },
    loadChildren: () => import('./payroll/payroll.routes').then(m => m.PAYROLL_ROUTES),
  },

  // ── ASSETS (HR admin — tenant only) ───────────────────────────────────────
  {
    path: 'assets',
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.Assets' },
    loadChildren: () => import('./assets/assets.routes').then(m => m.ASSETS_ROUTES),
  },
  {
    path: 'helpdesk',
    canActivate: [authGuard],
        data: { requiredPolicy: 'HR.Dashboard.Tenant' },
    loadChildren: () =>
      import('./helpdesk/helpdesk.routes').then(m => m.HELPDESK_ROUTES),
  },
  // ── REPORTS (HR admin — tenant only) ──────────────────────────────────────
  {
    path: 'reports',
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Reports' },
    loadChildren: () => import('./reports/reports.routes').then(m => m.REPORTS_ROUTES),
  },

  // ── SETUP — Branches & Shifts (tenant only) ────────────────────────────────
  {
    path: 'branches',
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.Branches' },
    loadChildren: () => import('./branches/branches.routes').then(m => m.BRANCHES_ROUTES),
  },
  {
    path: 'shifts',
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.Shifts' },
    loadChildren: () => import('./shifts/shifts.routes').then(m => m.SHIFTS_ROUTES),
  },

  // ── SETUP — Departments (ABP Organization Units, tenant only) ────────────
  {
    path: 'departments',
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.Departments' },
    loadChildren: () => import('./departments/departments.routes').then(m => m.DEPARTMENTS_ROUTES),
  },

  // ── ABP (open-source) modules ─────────────────────────────────────────────
  { path: 'account',               loadChildren: () => import('@abp/ng.account').then(m => m.createRoutes()) },
  { path: 'identity',              loadChildren: () => import('@abp/ng.identity').then(m => m.createRoutes()) },
  { path: 'tenant-management',     loadChildren: () => import('@abp/ng.tenant-management').then(m => m.createRoutes()) },
  { path: 'setting-management',    loadChildren: () => import('@abp/ng.setting-management').then(m => m.createRoutes()) },
  { path: 'gdpr-cookie-consent',   loadChildren: () => import('./gdpr-cookie-consent/gdpr-cookie-consent.routes').then(m => m.GDPR_COOKIE_CONSENT_ROUTES) },

  // Catch-all
  { path: '**', redirectTo: '/dashboard' },
];