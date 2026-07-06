import { inject, provideAppInitializer } from '@angular/core';
import { Router } from '@angular/router';
import { UserMenuService } from '@abp/ng.theme.shared';

// Registered as an app initializer — NOT from a component's ngOnInit — so this item is added
// to UserMenuService in the same bootstrap phase LeptonX uses to register its own built-in
// account-dropdown items (Sessions, External Logins, Linked Accounts, etc. — see
// LEPTON_X_USER_MENU_PROVIDERS inside provideThemeLeptonX()). Adding it later from a component
// loses the race against the dropdown's initial render and the item silently never shows up.
//
// IMPORTANT: the dropdown only ever reads `item.textTemplate.{icon,text}` (see
// AbpSettingsService.setUserMenuGroups() in @volosoft/abp.ng.theme.lepton-x) — every built-in
// item (Sessions, MyAccount, etc.) sets `textTemplate`, none use the generic NavItem `name`/`icon`
// fields. Using `name`/`icon` here silently renders a blank, invisible row instead of erroring.
export const USER_MENU_PROVIDER = provideAppInitializer(() => {
  const userMenu = inject(UserMenuService);
  const router = inject(Router);

  // A plain object, not `new UserMenu(...)` — addItems() constructs `new this.baseClass(item)`
  // internally (see AbstractMenuService), and UserMenu's inherited constructor is typed to only
  // accept Partial<NavItem>, which doesn't include textTemplate even though the class has it.
  userMenu.addItems([
    {
      id: 'ArielHR.ViewProfile',
      order: 1,
      textTemplate: {
        text: 'View Profile',
        icon: 'fas fa-address-card',
      },
      action: () => router.navigate(['/my-profile']),
    },
  ]);
});
