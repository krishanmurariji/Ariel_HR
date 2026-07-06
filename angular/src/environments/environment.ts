import { Environment } from '@abp/ng.core';

const baseUrl = 'http://localhost:4200';

const oAuthConfig = {
  issuer: 'https://localhost:44338/',
  redirectUri: baseUrl,
  clientId: 'HR_App',
  responseType: 'code',
  scope: 'offline_access HR',
  requireHttps: true,
  // Refresh the access token when 75% of its lifetime has elapsed
  // (i.e. after ~45 min for a 1-hour token) so it never reaches expiry mid-session.
  timeoutFactor: 0.75,
  impersonation: {
    tenantImpersonation: true,
    userImpersonation: true,
  }
};

export const environment = {
  production: false,
  application: {
    baseUrl,
    name: 'Ariel HR',
  },
  oAuthConfig,
  apis: {
    default: {
      url: 'https://localhost:44338',
      rootNamespace: 'Ariel.HR',
    },
    AbpAccountPublic: {
      url: oAuthConfig.issuer,
      rootNamespace: 'AbpAccountPublic',
    },
  },
} as Environment;
