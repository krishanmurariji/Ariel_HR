import { Injectable } from '@angular/core';
import {
  HttpInterceptor,
  HttpRequest,
  HttpHandler,
  HttpEvent,
  HttpResponse,
} from '@angular/common/http';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { ConfigStateService } from '@abp/ng.core';

/**
 * Overrides ABP Identity localization keys so that the built-in
 * Organization Units and Roles pages display as "Departments" and
 * "Designations" respectively — both in the grid headings and any
 * dialog / action labels produced by the ABP Identity UI.
 *
 * Only applies when a tenant is active; host context is left unchanged.
 */
@Injectable()
export class LocalizationOverrideInterceptor implements HttpInterceptor {
  constructor(private configState: ConfigStateService) {}

  private get isTenantContext(): boolean {
    const tenant = this.configState.getOne('currentTenant');
    return tenant?.isAvailable === true;
  }

  private readonly OVERRIDES: Record<string, string> = {
    // Organization Units → Departments
    OrganizationUnits: 'Departments',
    OrganizationUnit: 'Department',
    'OrganizationUnit:AddMember': 'Add Member to Department',
    'OrganizationUnit:AddRole': 'Add Designation to Department',
    'OrganizationUnit:AddRoles': 'Add Designations',
    'OrganizationUnit:Members': 'Department Members',
    'OrganizationUnit:Roles': 'Designations in Department',
    'NewOrganizationUnit': 'New Department',
    'EditOrganizationUnit': 'Edit Department',
    'DeleteOrganizationUnit': 'Delete Department',
    'OrganizationUnitDeletionConfirmationMessage':
      'This department will be deleted. Are you sure?',

    // Roles → Designations
    Roles: 'Designations',
    Role: 'Designation',
    NewRole: 'New Designation',
    EditRole: 'Edit Designation',
    DeleteRole: 'Delete Designation',
    'RoleDeletionConfirmationMessage': 'This designation will be deleted. Are you sure?',
    'DisplayName:RoleName': 'Designation Name',
    'Permissions:RoleName': 'Designation Name',
  };

  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    if (!req.url.includes('/api/abp/application-localization')) {
      return next.handle(req);
    }

    // Host context — leave ABP's original labels intact.
    if (!this.isTenantContext) {
      return next.handle(req);
    }

    return next.handle(req).pipe(
      map(event => {
        if (
          event instanceof HttpResponse &&
          event.body?.resources?.AbpIdentity?.texts
        ) {
          const patchedTexts = {
            ...event.body.resources.AbpIdentity.texts,
            ...this.OVERRIDES,
          };

          const patchedBody = {
            ...event.body,
            resources: {
              ...event.body.resources,
              AbpIdentity: {
                ...event.body.resources.AbpIdentity,
                texts: patchedTexts,
              },
            },
          };

          return event.clone({ body: patchedBody });
        }
        return event;
      })
    );
  }
}
