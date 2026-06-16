import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import type { AuthAccount, AuthSessionResult, IAuthProvider } from "./IAuthProvider";
import { authProvider as defaultProvider } from "./ExpoAuthSessionProvider";

interface AuthContextValue {
  isReady: boolean;
  isAuthenticated: boolean;
  account: AuthAccount | null;
  signIn: () => Promise<AuthSessionResult>;
  signOut: () => Promise<void>;
  getAccessToken: () => Promise<string>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({
  children,
  provider = defaultProvider,
}: {
  children: ReactNode;
  provider?: IAuthProvider;
}) {
  const [isReady, setIsReady] = useState(false);
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [account, setAccount] = useState<AuthAccount | null>(null);

  useEffect(() => {
    let mounted = true;
    void (async () => {
      await provider.hydrate();
      const authed = await provider.isAuthenticated();
      if (mounted) {
        setIsAuthenticated(authed);
        setAccount(provider.getAccount());
        setIsReady(true);
      }
    })();
    return () => {
      mounted = false;
    };
  }, [provider]);

  const signIn = useCallback(async () => {
    const session = await provider.signIn();
    setIsAuthenticated(true);
    setAccount(session.account);
    return session;
  }, [provider]);

  const signOut = useCallback(async () => {
    await provider.signOut();
    setIsAuthenticated(false);
    setAccount(null);
  }, [provider]);

  const getAccessToken = useCallback(() => provider.getAccessToken(), [provider]);

  const value = useMemo(
    () => ({
      isReady,
      isAuthenticated,
      account,
      signIn,
      signOut,
      getAccessToken,
    }),
    [isReady, isAuthenticated, account, signIn, signOut, getAccessToken],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error("useAuth must be used within AuthProvider");
  }
  return ctx;
}
