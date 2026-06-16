import { Configuration, LogLevel, PublicClientApplication } from "@azure/msal-browser";

const portalClientId = import.meta.env.VITE_PORTAL_CLIENT_ID;
const redirectUri = import.meta.env.VITE_REDIRECT_URI ?? window.location.origin;
const apiAppId = import.meta.env.VITE_API_APP_ID;

if (!portalClientId || !apiAppId) {
  throw new Error("VITE_PORTAL_CLIENT_ID and VITE_API_APP_ID must be set in .env");
}

export const msalConfig: Configuration = {
  auth: {
    clientId: portalClientId,
    authority: "https://login.microsoftonline.com/organizations",
    redirectUri,
    postLogoutRedirectUri: redirectUri,
    navigateToLoginRequestUrl: true,
  },
  cache: {
    cacheLocation: "sessionStorage",
    storeAuthStateInCookie: false,
  },
  system: {
    loggerOptions: {
      logLevel: LogLevel.Warning,
    },
  },
};

export const apiScopes = [`api://${apiAppId}/access_as_user`];

export const loginRequest = {
  scopes: [...apiScopes, "openid", "profile", "email"],
};

export const msalInstance = new PublicClientApplication(msalConfig);
