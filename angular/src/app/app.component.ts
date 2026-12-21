import { Component, OnInit, inject } from '@angular/core';
import { DynamicLayoutComponent, LocalizationService, RoutesService } from '@abp/ng.core';
import { LoaderBarComponent } from '@abp/ng.theme.shared';

@Component({
  selector: 'app-root',
  template: `
    <abp-loader-bar />
    <!-- Pages not registered in RoutesService (e.g. /my-profile, /home) would otherwise get the
         *empty* layout: no menu, and the cards sit on the theme's dark page background. -->
    <abp-dynamic-layout defaultLayout="application" />
  `,
  imports: [LoaderBarComponent, DynamicLayoutComponent],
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
    // Rename and add icons for Identity Management built-in items.
    // (Departments are managed in Setup → Departments — the Organization Units
    //  page was part of the commercial Identity Pro module.)
    this.routes.patch('AbpIdentity::Roles',             { name: 'Designations', iconClass: 'fas fa-id-badge' });
    this.routes.patch('AbpIdentity::Users',             { iconClass: 'fas fa-users' });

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
