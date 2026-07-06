import { Routes } from '@angular/router';
import { authGuard, permissionGuard } from '@abp/ng.core';

export const RECRUITMENT_ROUTES: Routes = [
  { path: '', redirectTo: 'job-openings', pathMatch: 'full' },

  {
    path: 'job-openings',
    loadComponent: () =>
      import('./job-openings.component').then(m => m.JobOpeningsComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Recruitment.JobOpenings' },
  },

  {
    path: 'job-applications',
    loadComponent: () =>
      import('../job-application/job-application.component').then(m => m.JobApplicationComponent),
    canActivate: [authGuard, permissionGuard],
    // data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Recruitment.JobApplications' },
  },

  {
    path: 'employees',
    loadComponent: () =>
      import('../employees/employee.component').then(m => m.EmployeeComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Recruitment.Employees' },
  },

  {
    path: 'candidates',
    loadComponent: () =>
      import('../employees/candidate.component').then(m => m.CandidateComponent),
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Recruitment.Candidates' },
  },
];
