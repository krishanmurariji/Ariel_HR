import { Injectable } from '@angular/core';
import { RestService } from '@abp/ng.core';
import { Observable } from 'rxjs';
import { OrganizationNodeDto, OrganizationRoleDto } from '../api/models';

@Injectable({ providedIn: 'root' })
export class OrganizationService {
  constructor(private rest: RestService) {}

  getTree(): Observable<OrganizationNodeDto[]> {
    return this.rest.request<void, OrganizationNodeDto[]>({ method: 'GET', url: '/api/app/organization/tree' });
  }
  getLookup(): Observable<OrganizationNodeDto[]> {
    return this.rest.request<void, OrganizationNodeDto[]>({ method: 'GET', url: '/api/app/organization/lookup' });
  }
  getRoles(orgId: string): Observable<OrganizationRoleDto[]> {
    return this.rest.request<void, OrganizationRoleDto[]>({ method: 'GET', url: `/api/app/organization/${orgId}/roles` });
  }
}
