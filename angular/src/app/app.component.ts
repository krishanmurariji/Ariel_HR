import { Component, OnInit, inject } from '@angular/core';
import { GdprCookieConsentComponent } from '@volo/abp.ng.gdpr/config';
import { DynamicLayoutComponent, LocalizationService, RoutesService } from '@abp/ng.core';
import { LoaderBarComponent } from '@abp/ng.theme.shared';

@Component({
  selector: 'app-root',
  template: `
    <abp-loader-bar />
    <abp-dynamic-layout />
    <abp-gdpr-cookie-consent />
  `,
  imports: [LoaderBarComponent, DynamicLayoutComponent, GdprCookieConsentComponent],
})
export class AppComponent implements OnInit {
  private localization = inject(LocalizationService);
  private routes = inject(RoutesService);

  ngOnInit() {
    // All APP_INITIALIZERs (ABP config + localization fetch) are complete by
    // the time ngOnInit runs, so both calls below are guaranteed to apply.
    // (The "View Profile" account-menu item is registered separately via
    // USER_MENU_PROVIDER in app.config.ts — it must run as an APP_INITIALIZER
    // itself, not from here, see user-menu.provider.ts for why.)
    
    // 1. Rename nav-menu items (route names are rendered as literal strings,
    //    so this is independent of the localization system).
    // Rename and add icons for Identity Management built-in items
    this.routes.patch('AbpIdentity::OrganizationUnits', { name: 'Departments',  iconClass: 'fas fa-sitemap' });
    this.routes.patch('AbpIdentity::Roles',             { name: 'Designations', iconClass: 'fas fa-id-badge' });
    this.routes.patch('AbpIdentity::Users',             { iconClass: 'fas fa-users' });
    this.routes.patch('AbpIdentity::SecurityLogs',      { iconClass: 'fas fa-shield-alt' });

    // 2. Override localization keys used inside the grid pages (page titles,
    //    column headers, dialog labels, etc.).
    this.localization.addLocalization([
      {
        culture: 'en',
        resources: [
          {
            resourceName: 'AbpIdentity',
            texts: {
              OrganizationUnits: 'Departments',
              OrganizationUnit: 'Department',
              NewOrganizationUnit: 'New Department',
              EditOrganizationUnit: 'Edit Department',
              DeleteOrganizationUnit: 'Delete Department',
              OrganizationUnitDeletionConfirmationMessage:
                'This department will be deleted. Are you sure?',
              'OrganizationUnit:AddMember': 'Add Member to Department',
              'OrganizationUnit:AddRole': 'Add Designation to Department',
              'OrganizationUnit:AddRoles': 'Add Designations',
              'OrganizationUnit:Members': 'Department Members',
              'OrganizationUnit:Roles': 'Designations in Department',
              Roles: 'Designations',
              Role: 'Designation',
              NewRole: 'New Designation',
              EditRole: 'Edit Designation',
              DeleteRole: 'Delete Designation',
              RoleDeletionConfirmationMessage:
                'This designation will be deleted. Are you sure?',
              'DisplayName:RoleName': 'Designation Name',
            } as Record<string, string>,
          },
        ],
      },
    ]);
  }
}
