import { Environment } from '@abp/ng.core';

// Address of the deployed API (the MonsterASP site), without a trailing slash.
// This is the only value to change before a production build - see DEPLOYMENT.md.
const apiUrl = 'https://YOUR-API-SITE.runasp.net';

// The address the app itself is served from (Cloudflare Pages URL or your custom domain),
// read at runtime so the same build works on *.pages.dev and on a custom domain.
// Login only works from an address that is in the API's App__CorsOrigins and
// App__RedirectAllowedUrls and is the HR_App RootUrl given to DbMigrator.
const baseUrl = window.location.origin;

const oAuthConfig = {
  issuer: `${apiUrl}/`,
  redirectUri: baseUrl,
  clientId: 'HR_App',
  responseType: 'code',
  scope: 'offline_access HR',
  requireHttps: true,
};

export const environment = {
  production: true,
  application: {
    baseUrl,
    name: 'Ariel HR',
  },
  oAuthConfig,
  apis: {
    default: {
      url: apiUrl,
      rootNamespace: 'Ariel.HR',
    },
  },
} as Environment;
