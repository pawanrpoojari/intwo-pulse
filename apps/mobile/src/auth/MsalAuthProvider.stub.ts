/**
 * STUB — MsalAuthProvider (react-native-msal)
 *
 * Do NOT use this in Expo Go. It requires a custom development build because
 * react-native-msal is a native module and needs a bundle-id-specific msauth URL
 * scheme (config plugin) to avoid iOS App Store rejection.
 *
 * To swap providers: implement IAuthProvider here, then change the export in
 * AuthContext.tsx from ExpoAuthSessionProvider to MsalAuthProvider.
 */
import type { AuthAccount, AuthSessionResult, IAuthProvider } from "./IAuthProvider";

export class MsalAuthProvider implements IAuthProvider {
  async hydrate(): Promise<void> {
    throw new Error("MsalAuthProvider requires a development build — not available in Expo Go.");
  }

  getAccount(): AuthAccount | null {
    return null;
  }

  async isAuthenticated(): Promise<boolean> {
    return false;
  }

  async signIn(): Promise<AuthSessionResult> {
    throw new Error("MsalAuthProvider requires a development build — not available in Expo Go.");
  }

  async signOut(): Promise<void> {
    throw new Error("MsalAuthProvider requires a development build — not available in Expo Go.");
  }

  async refreshSession(): Promise<void> {
    throw new Error("MsalAuthProvider requires a development build — not available in Expo Go.");
  }

  async getAccessToken(): Promise<string> {
    throw new Error("MsalAuthProvider requires a development build — not available in Expo Go.");
  }
}
