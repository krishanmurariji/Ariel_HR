import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { CurrentTenantDto, ConfigStateService } from '@abp/ng.core';
import { DashboardComponent } from './dashboard.component';
import { HostDashboardComponent } from './host-dashboard/host-dashboard.component';

/**
 * Smart router component:
 * - When running in HOST context (no active tenant) → shows the ABP HostDashboardComponent
 *   with audit-log and SaaS widgets.
 * - When running in TENANT context → shows the custom HRMS DashboardComponent.
 */
@Component({
  selector: 'app-smart-dashboard',
  standalone: true,
  imports: [CommonModule, DashboardComponent, HostDashboardComponent],
  templateUrl: './smart-dashboard.component.html',
})
export class SmartDashboardComponent implements OnInit {
  isHost = false;

  constructor(private configState: ConfigStateService) {}

  ngOnInit() {
    const currentTenant = this.configState.getOne('currentTenant') as CurrentTenantDto;
    // isAvailable is true when logged in under a specific tenant; false means we are the host.
    this.isHost = !currentTenant?.isAvailable;
  }
}
