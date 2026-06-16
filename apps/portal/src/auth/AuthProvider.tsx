import { MsalProvider } from "@azure/msal-react";
import { useEffect, type ReactNode } from "react";
import { msalInstance } from "./msalConfig";

export function AuthProvider({ children }: { children: ReactNode }) {
  useEffect(() => {
    void msalInstance.initialize().then(() => {
      const accounts = msalInstance.getAllAccounts();
      if (accounts.length > 0 && !msalInstance.getActiveAccount()) {
        msalInstance.setActiveAccount(accounts[0]);
      }

      void msalInstance.handleRedirectPromise().then((result) => {
        if (result?.account) {
          msalInstance.setActiveAccount(result.account);
        }
      });
    });
  }, []);

  return <MsalProvider instance={msalInstance}>{children}</MsalProvider>;
}
