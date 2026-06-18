import * as AuthSession from "expo-auth-session";
import * as WebBrowser from "expo-web-browser";
import type { AuthAccount, AuthSessionResult, IAuthProvider } from "./IAuthProvider";
import {
  AUTH_SCOPES,
  DISCOVERY,
  MOBILE_CLIENT_ID,
  REDIRECT_URI,
  TOKEN_REFRESH_BUFFER_MINUTES,
} from "./authConfig";
import { clearTokens, loadTokens, saveTokens } from "./tokenStorage";

WebBrowser.maybeCompleteAuthSession();

export class ExpoAuthSessionProvider implements IAuthProvider {
  private account: AuthAccount | null = null;

  private accessToken: string | null = null;

  private refreshToken: string | null = null;

  private expiresAt: number | null = null;

  async hydrate(): Promise<void> {
    const stored = await loadTokens();
    if (!stored) {
      return;
    }

    this.accessToken = stored.accessToken;
    this.refreshToken = stored.refreshToken ?? null;
    this.expiresAt = stored.expiresAt ?? null;
    this.account = stored.account ?? null;
  }

  getAccount(): AuthAccount | null {
    return this.account;
  }

  async isAuthenticated(): Promise<boolean> {
    if (!this.accessToken) {
      await this.hydrate();
    }

    if (!this.accessToken) {
      return false;
    }

    try {
      await this.getAccessToken();
      return true;
    } catch {
      return false;
    }
  }

  async signIn(): Promise<AuthSessionResult> {
    const request = new AuthSession.AuthRequest({
      clientId: MOBILE_CLIENT_ID,
      scopes: AUTH_SCOPES,
      redirectUri: REDIRECT_URI,
      responseType: AuthSession.ResponseType.Code,
      usePKCE: true,
    });

    await request.makeAuthUrlAsync(DISCOVERY);
    const result = await request.promptAsync(DISCOVERY, {
      // Keep the auth session alive while the app resumes from the system browser.
      showInRecents: true,
    });

    if (result.type !== "success" || !result.params.code) {
      throw new Error(
        result.type === "cancel" || result.type === "dismiss"
          ? "Sign-in was cancelled."
          : "Sign-in failed. Please try again.",
      );
    }

    const tokenResponse = await exchangeCodeWithRetry(request, result.params.code);

    await this.applyTokenResponse(tokenResponse);

    if (!this.accessToken) {
      throw new Error("No access token was returned from Microsoft sign-in.");
    }

    return {
      account: this.account ?? {},
      accessToken: this.accessToken,
    };
  }

  async signOut(): Promise<void> {
    this.accessToken = null;
    this.refreshToken = null;
    this.expiresAt = null;
    this.account = null;
    await clearTokens();
  }

  async refreshSession(): Promise<void> {
    if (!this.refreshToken) {
      await this.hydrate();
    }
    if (!this.refreshToken) {
      throw new Error("Session expired. Please sign in again.");
    }
    await this.refreshAccessToken();
  }

  async getAccessToken(): Promise<string> {
    if (!this.accessToken) {
      await this.hydrate();
    }

    if (!this.accessToken) {
      throw new Error("Not signed in");
    }

    if (this.shouldRefresh()) {
      await this.refreshAccessToken();
    }

    if (!this.accessToken) {
      throw new Error("Not signed in");
    }

    return this.accessToken;
  }

  private shouldRefresh(): boolean {
    if (!this.expiresAt) {
      return false;
    }

    const bufferMs = TOKEN_REFRESH_BUFFER_MINUTES * 60 * 1000;
    return Date.now() >= this.expiresAt - bufferMs;
  }

  private async refreshAccessToken(): Promise<void> {
    if (!this.refreshToken) {
      throw new Error("Session expired. Please sign in again.");
    }

    const tokenResponse = await AuthSession.refreshAsync(
      {
        clientId: MOBILE_CLIENT_ID,
        refreshToken: this.refreshToken,
      },
      DISCOVERY,
    );

    await this.applyTokenResponse(tokenResponse);
  }

  private async applyTokenResponse(tokenResponse: AuthSession.TokenResponse): Promise<void> {
    this.accessToken = tokenResponse.accessToken;
    this.refreshToken = tokenResponse.refreshToken ?? this.refreshToken;
    this.expiresAt = tokenResponse.expiresIn
      ? Date.now() + tokenResponse.expiresIn * 1000
      : null;

    if (tokenResponse.idToken) {
      const claims = decodeJwtPayload(tokenResponse.idToken);
      this.account = {
        id: typeof claims.oid === "string" ? claims.oid : undefined,
        email: typeof claims.preferred_username === "string"
          ? claims.preferred_username
          : typeof claims.email === "string"
            ? claims.email
            : undefined,
        name: typeof claims.name === "string" ? claims.name : undefined,
      };
    }

    await saveTokens({
      accessToken: this.accessToken,
      refreshToken: this.refreshToken ?? undefined,
      expiresAt: this.expiresAt ?? undefined,
      account: this.account ?? undefined,
    });
  }
}

function decodeJwtPayload(token: string): Record<string, unknown> {
  try {
    const payload = token.split(".")[1];
    const json = atob(payload.replace(/-/g, "+").replace(/_/g, "/"));
    return JSON.parse(json) as Record<string, unknown>;
  } catch {
    return {};
  }
}

async function exchangeCodeWithRetry(
  request: AuthSession.AuthRequest,
  code: string,
  attempts = 3,
): Promise<AuthSession.TokenResponse> {
  let lastError: unknown;
  for (let attempt = 0; attempt < attempts; attempt++) {
    try {
      if (attempt > 0) {
        await new Promise((resolve) => setTimeout(resolve, 400 * attempt));
      }

      return await AuthSession.exchangeCodeAsync(
        {
          clientId: MOBILE_CLIENT_ID,
          code,
          redirectUri: REDIRECT_URI,
          extraParams: {
            code_verifier: request.codeVerifier ?? "",
          },
        },
        DISCOVERY,
      );
    } catch (error) {
      lastError = error;
      const message = error instanceof Error ? error.message.toLowerCase() : String(error).toLowerCase();
      const retryable =
        message.includes("cancel") ||
        message.includes("abort") ||
        message.includes("network") ||
        message.includes("fetch failed");
      if (!retryable || attempt === attempts - 1) {
        break;
      }
    }
  }

  const message =
    lastError instanceof Error ? lastError.message : "Microsoft sign-in could not be completed.";
  if (message.toLowerCase().includes("cancel")) {
    throw new Error(
      "Microsoft sign-in was interrupted. Close other apps, try again, and complete sign-in before returning to Intwo Pulse.",
    );
  }

  throw new Error(`Microsoft sign-in failed: ${message}`);
}

/** Default auth provider — swap this binding to use MsalAuthProvider in a dev build. */
export const authProvider: IAuthProvider = new ExpoAuthSessionProvider();
