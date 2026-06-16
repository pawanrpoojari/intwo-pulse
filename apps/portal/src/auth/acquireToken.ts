import { InteractionRequiredAuthError } from "@azure/msal-browser";
import { useMsal } from "@azure/msal-react";
import { apiScopes, loginRequest, msalInstance } from "./msalConfig";

export async function acquireApiToken(): Promise<string> {
  await msalInstance.initialize();
  const account = msalInstance.getActiveAccount() ?? msalInstance.getAllAccounts()[0];

  if (!account) {
    throw new Error("Not signed in");
  }

  try {
    const result = await msalInstance.acquireTokenSilent({
      scopes: apiScopes,
      account,
    });
    return result.accessToken;
  } catch (error) {
    if (error instanceof InteractionRequiredAuthError) {
      const result = await msalInstance.acquireTokenPopup({
        scopes: apiScopes,
        account,
      });
      return result.accessToken;
    }
    throw error;
  }
}

export function useAuthActions() {
  const { instance } = useMsal();

  return {
    signIn: () => instance.loginRedirect(loginRequest),
    signOut: () =>
      instance.logoutRedirect({
        account: instance.getActiveAccount() ?? undefined,
      }),
  };
}
