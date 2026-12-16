import { Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LocalizationPipe, PermissionService, RestService } from '@abp/ng.core';
import { PageComponent } from '@abp/ng.components/page';

interface TenantSummary {
  id: string;
  name: string;
}

const TENANTS_POLICY = 'AbpTenantManagement.Tenants';

/**
 * Dashboard shown in the HOST context (no active tenant).
 *
 * The previous version used ABP Commercial widgets (audit-log charts, SaaS
 * editions/tenants widgets, commercial date-range picker). This version only
 * uses the open-source Tenant Management API.
 */
@Component({
  selector: 'app-host-dashboard',
  standalone: true,
  templateUrl: './host-dashboard.component.html',
  imports: [RouterLink, PageComponent, LocalizationPipe],
})
export class HostDashboardComponent implements OnInit {
  private rest = inject(RestService);
  private permission = inject(PermissionService);

  canManageTenants = false;
  tenants: TenantSummary[] = [];
  totalTenants = 0;
  loading = false;
  loadError = '';

  ngOnInit() {
    this.canManageTenants = this.permission.getGrantedPolicy(TENANTS_POLICY);
    if (this.canManageTenants) {
      this.refresh();
    }
  }

  refresh() {
    this.loading = true;
    this.loadError = '';
    this.rest
      .request<any, { totalCount: number; items: TenantSummary[] }>(
        {
          method: 'GET',
          url: '/api/multi-tenancy/tenants',
          params: { maxResultCount: 10, sorting: 'creationTime desc' },
        },
        { skipHandleError: true },
      )
      .subscribe({
        next: r => {
          this.tenants = r?.items ?? [];
          this.totalTenants = r?.totalCount ?? 0;
          this.loading = false;
        },
        error: () => {
          this.loading = false;
          this.loadError = 'Could not load tenants.';
        },
      });
  }
}
