import { Environment } from '@adventureworks-web/shared/util';

export const environment: Environment = {
  production: true,
  defaultLocale: 'en',
  api: {
    primary: { baseUrl: '__API_BASE_URL__', name: 'AdventureWorks API' },
  },
  appInsights: {
    connectionString: '__APP_INSIGHTS_CONNECTION_STRING__',
    cloudRoleName: 'AdventureWorks.Web',
  },
  auth: {
    authority: '__ENTRA_AUTHORITY__',
    clientId: '__ENTRA_CLIENT_ID__',
    redirectUri: '__ENTRA_REDIRECT_URI__',
    postLogoutRedirectUri: '__ENTRA_POST_LOGOUT_REDIRECT_URI__',
    scopes: ['__ENTRA_API_SCOPE__'],
  },
  signalr: {
    hubUrl: '__SIGNALR_HUB_URL__',
  },
  // Blank after deployment where no Notification Hub exists, which leaves that connection off.
  notificationHub: {
    hubUrl: '__NOTIFICATION_HUB_URL__',
    trustedOrigins: ['__NOTIFICATION_HUB_URL__'],
  },
};
