/** Configuration for a single API backend endpoint. */
export interface ApiEndpoint {
  /** Base URL for API requests (e.g., 'https://localhost:5001/api' or '/api'). */
  baseUrl: string;
  /** Human-readable name for logging and diagnostics. */
  name: string;
  /** Optional per-API OAuth scopes. Falls back to global auth.scopes if not specified. */
  scopes?: string[];
}

/** SignalR hub configuration for real-time messaging. */
export interface SignalRHubConfig {
  /** Absolute or relative URL for the SignalR hub endpoint. */
  hubUrl: string;
  /** Optional allowlist of trusted origins for absolute hub URLs. */
  trustedOrigins?: string[];
  /** Optional per-hub OAuth scopes. Falls back to auth.scopes if not specified. */
  scopes?: string[];
  /** Retry delays (ms) used by SignalR automatic reconnect. */
  reconnectDelaysMs?: number[];
}

/** Typed environment configuration consumed across the workspace. */
export interface Environment {
  /** Whether the app is running in production mode. */
  production: boolean;
  /** Default locale for i18n (e.g., 'en'). */
  defaultLocale: string;
  /** API endpoint registry. `primary` is required; additional endpoints are optional. */
  api: {
    primary: ApiEndpoint;
    [key: string]: ApiEndpoint;
  };
  /** Azure Application Insights configuration for telemetry and distributed tracing. */
  appInsights?: {
    /** Connection string from Azure Portal (includes instrumentation key + endpoints). */
    connectionString: string;
    /** Cloud role name shown in the Application Map (e.g., 'AdventureWorks.Web'). */
    cloudRoleName: string;
  };
  /** Optional Microsoft Entra ID authentication settings. */
  auth?: {
    /** Authority URL (e.g., 'https://login.microsoftonline.com/{tenant}'). */
    authority: string;
    /** Application (client) ID registered in Entra ID. */
    clientId: string;
    /** Redirect URI after authentication. */
    redirectUri: string;
    /** Redirect URI after logout. */
    postLogoutRedirectUri: string;
    /** OAuth 2.0 scopes to request (e.g., ['api://{clientId}/access_via_group_assignments']). */
    scopes: string[];
  };
  /** Optional SignalR hub configuration. */
  signalr?: SignalRHubConfig;
  /** Optional Notification Hub. `hubUrl` is the Functions app's API root, which serves `/negotiate`. */
  notificationHub?: SignalRHubConfig;
}
