import Constants from "expo-constants";
import * as AuthSession from "expo-auth-session";

const extra = Constants.expoConfig?.extra ?? {};

export const API_APP_ID = (extra.apiAppId as string) ?? "1c7e89ef-3e17-44ba-a3e7-b61ee51db999";
export const MOBILE_CLIENT_ID =
  (extra.mobileClientId as string) ?? "77c8311c-c821-4dd8-ad62-9ba8b117d127";
export const API_BASE_URL = (extra.apiBaseUrl as string) ?? "http://localhost:5140";

export const AUTHORITY = "https://login.microsoftonline.com/organizations/oauth2/v2.0";

export const AUTH_SCOPES = [
  `api://${API_APP_ID}/access_as_user`,
  "openid",
  "profile",
  "email",
  "offline_access",
];

/**
 * Redirect URI for Microsoft Entra (Intwo Pulse Mobile app registration).
 * In Expo Go this resolves to an exp:// URI; in a dev/production build it uses intwopulse://auth.
 */
export const REDIRECT_URI = AuthSession.makeRedirectUri({
  scheme: "intwopulse",
  path: "auth",
});

export const DISCOVERY: AuthSession.DiscoveryDocument = {
  authorizationEndpoint: `${AUTHORITY}/authorize`,
  tokenEndpoint: `${AUTHORITY}/token`,
};

/** Minutes before expiry when getAccessToken() proactively refreshes. */
export const TOKEN_REFRESH_BUFFER_MINUTES = 5;

if (__DEV__) {
  console.info("[Intwo Pulse] OAuth redirect URI:", REDIRECT_URI);
}
