import { Environment } from '@abp/ng.core';

const baseUrl = 'https://ariel-hr.runasp.net';

const oAuthConfig = {
  issuer: 'https://ariel-hr.runasp.net/',
  redirectUri: baseUrl,
  clientId: 'HR_App',
  responseType: 'code',
  scope: 'offline_access HR',
  requireHttps: true,
  impersonation: {
    tenantImpersonation: true,
    userImpersonation: true,
  }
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
      url: 'https://ariel-hr.runasp.net',
      rootNamespace: 'Ariel.HR',
    },
    AbpAccountPublic: {
      url: oAuthConfig.issuer,
      rootNamespace: 'AbpAccountPublic',
    },
  },
} as Environment;
