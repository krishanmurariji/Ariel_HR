import { Routes } from '@angular/router';
import { authGuard, permissionGuard } from '@abp/ng.core';
import { HelpdeskComponent } from './helpdesk.component';
import { MyTicketsComponent } from './my-tickets.component';

export const HELPDESK_ROUTES: Routes = [
  {
    // Admin view — manage all tickets
    path: '',
    component: HelpdeskComponent,
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Helpdesk' },
  },
  {
    // Inbox — assigned tickets for the current user
    path: 'my-tickets',
    component: MyTicketsComponent,
    canActivate: [authGuard, permissionGuard],
    data: { requiredPolicy: 'HR.Dashboard.Tenant && ArielHR.Inbox.MyTickets' },
  },
];
