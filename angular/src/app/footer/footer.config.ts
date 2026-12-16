import { inject, provideAppInitializer } from '@angular/core';
import { FooterLinksService } from '@volo/ngx-lepton-x.core';

// LeptonX Lite's layout (lpx-layout, OnPush) only notices a footer registered through
// ReplaceableComponentsService when something else re-renders it, so on a fresh load some
// pages kept the theme's default "Lepton Theme by Volosoft" footer. Feeding our values to
// the theme's own footer renders the same footer on every page.
//
// The theme renders "<year>© <brandName> by <authorName>" when brandUrl is set. brandUrl is
// left empty and the year goes into authorName, giving "<year>© Ariel Software Solutions Pvt. Ltd."
const SITE = 'https://www.arielsoftwares.com';

export const FOOTER_PROVIDER = [
  provideAppInitializer(() => {
    inject(FooterLinksService).setFooterInfo({
      brandName: '',
      brandUrl: '',
      authorName: `${new Date().getFullYear()}© Ariel Software Solutions Pvt. Ltd.`,
      authorUrl: `${SITE}/`,
      links: [
        { text: 'About', link: `${SITE}/about-ariel-software-solutions/` },
        { text: 'Privacy', link: `${SITE}/privacy-policy/` },
        { text: 'Contact', link: `${SITE}/contact-us/` },
      ],
    });
  }),
];
