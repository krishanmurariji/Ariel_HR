import { RoutesService, eLayoutType } from '@abp/ng.core';
import { inject, provideAppInitializer } from '@angular/core';

export const APP_ROUTE_PROVIDER = [
  provideAppInitializer(() => {
    configureRoutes();
  }),
];

function configureRoutes() {
  const routes = inject(RoutesService);

  routes.add([

    // ── DASHBOARD ─────────────────────────────────────────────────────────────
    {
      path: '/dashboard',
      name: '::Menu:Dashboard',
      iconClass: 'fas fa-chart-line',
      order: 2,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Host || HR.Dashboard.Tenant',
    },

    // ── ME (employee self-service — tenant only) ──────────────────────────────
    // LeptonX automatically hides this group when all children are hidden
    {
      path: '/attendance',
      name: 'Me',
      iconClass: 'fas fa-user-circle',
      order: 4,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Me',
    },
    {
      path: '/attendance/logs',
      name: 'My Attendance',
      iconClass: 'fas fa-user-clock',
      parentName: 'Me',
      order: 41,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Me.Attendance',
    },
    {
      path: '/attendance/leave/apply',
      name: 'My Leaves',
      iconClass: 'fas fa-umbrella-beach',
      parentName: 'Me',
      order: 42,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Me.Leaves',
    },
    {
      path: '/attendance/my-payslip',
      name: 'My Payslip',
      iconClass: 'fas fa-file-invoice-dollar',
      parentName: 'Me',
      order: 43,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Me.Payslip',
    },

    // ── INBOX (self-service requests — tenant only) ───────────────────────────
    // LeptonX automatically hides this group when all children are hidden
    {
      path: '/helpdesk/my-tickets',
      name: 'Inbox',
      iconClass: 'fas fa-inbox',
      order: 5,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Inbox',
    },
    {
      path: '/helpdesk/my-tickets',
      name: 'My Tickets',
      iconClass: 'fas fa-ticket-alt',
      parentName: 'Inbox',
      order: 51,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Inbox.MyTickets',
    },
    {
      path: '/attendance/leave/requests',
      name: 'Leave Requests',
      iconClass: 'fas fa-calendar-check',
      parentName: 'Inbox',
      order: 52,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Inbox.LeaveRequests',
    },
    {
      path: '/attendance/regularization',
      name: 'Regularization',
      iconClass: 'fas fa-pencil-alt',
      parentName: 'Inbox',
      order: 53,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Inbox.Regularization',
    },

    // ── RECRUITMENT (HR admin — tenant only) ──────────────────────────────────
    // Parent permission: ArielHR.Recruitment
    // Each child uses its own sub-permission — ABP auto-implies the parent
    // when any child is granted, so the group becomes visible automatically.
    {
      path: '/recruitment',
      name: 'Recruitment',
      iconClass: 'fas fa-user-plus',
      order: 6,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Recruitment',
    },
    {
      path: '/recruitment/employees',
      name: 'Employees',
      iconClass: 'fas fa-users',
      parentName: 'Recruitment',
      order: 61,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Recruitment.Employees',
    },
    {
      path: '/recruitment/job-openings',
      name: 'Job Openings',
      iconClass: 'fas fa-briefcase',
      parentName: 'Recruitment',
      order: 62,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Recruitment.JobOpenings',
    },
    {
      path: '/recruitment/job-applications',
      name: 'Job Applications',
      iconClass: 'fas fa-file-alt',
      parentName: 'Recruitment',
      order: 63,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Recruitment.JobApplications',
    },
    {
      path: '/recruitment/candidates',
      name: 'Candidates',
      iconClass: 'fas fa-user-tie',
      parentName: 'Recruitment',
      order: 64,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Recruitment.Candidates',
    },

    // ── PAYROLL (HR admin — tenant only) ──────────────────────────────────────
    {
      path: '/payroll',
      name: 'Payroll',
      iconClass: 'fas fa-money-check-alt',
      order: 7,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Payroll',
    },
    {
      path: '/payroll/runs',
      name: 'Payroll Runs',
      iconClass: 'fas fa-calendar-alt',
      parentName: 'Payroll',
      order: 71,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Payroll.Runs',
    },
    {
      path: '/payroll/structures',
      name: 'Salary Structures',
      iconClass: 'fas fa-layer-group',
      parentName: 'Payroll',
      order: 72,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Payroll.SalaryStructure',
    },

    // ── SETUP (HR admin — tenant only) ────────────────────────────────────────
    {
      path: '/setup',
      name: 'Setup',
      iconClass: 'fas fa-cog',
      order: 20,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup',
    },
    {
      path: '/branches',
      name: 'Branches',
      iconClass: 'fas fa-code-branch',
      parentName: 'Setup',
      order: 201,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.Branches',
    },
    {
      path: '/shifts',
      name: 'Shifts',
      iconClass: 'fas fa-business-time',
      parentName: 'Setup',
      order: 202,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.Shifts',
    },
    {
      path: '/attendance/leave/balances',
      name: 'Leave Balances',
      iconClass: 'fas fa-wallet',
      parentName: 'Setup',
      order: 203,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.LeaveBalance',
    },
    {
      path: '/attendance/holiday',
      name: 'Holidays',
      iconClass: 'fas fa-calendar-day',
      parentName: 'Setup',
      order: 204,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.Holidays',
    },
    {
      path: '/assets',
      name: 'Assets',
      iconClass: 'fas fa-laptop',
      parentName: 'Setup',
      order: 205,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.Assets',
    },
    {
      path: '/departments',
      name: 'Departments',
      iconClass: 'fas fa-sitemap',
      parentName: 'Setup',
      order: 206,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Setup.Departments',
    },

    // ── HELPDESK (admin view — tenant only) ───────────────────────────────────
    {
      path: '/helpdesk',
      name: 'Helpdesk',
      iconClass: 'fas fa-headset',
      order: 11,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Helpdesk',
    },

    // ── ORGANIZATION TREE (tenant only) ─────────────────────────────────────
    {
      path: '/reporting-hierarchy',
      name: 'Organization Tree',
      iconClass: 'fas fa-sitemap',
      order: 12,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.ReportingHierarchy',
    },

    // ── REPORTS (HR admin — tenant only) ─────────────────────────────────────
    {
      path: '/reports',
      name: 'Reports',
      iconClass: 'fas fa-chart-bar',
      order: 10,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Reports',
    },
    {
      path: '/reports/attendance',
      name: 'Attendance',
      iconClass: 'fas fa-calendar-check',
      parentName: 'Reports',
      order: 101,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Reports.Attendance',
    },
    {
      path: '/reports/leaves',
      name: 'Leaves',
      iconClass: 'fas fa-umbrella-beach',
      parentName: 'Reports',
      order: 102,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Reports.Leave',
    },
    {
      path: '/reports/payroll',
      name: 'Payroll Reports',
      iconClass: 'fas fa-rupee-sign',
      parentName: 'Reports',
      order: 103,
      layout: eLayoutType.application,
      requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Reports.Payroll',
    },

  ]);
}
