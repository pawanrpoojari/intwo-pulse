export interface AuthAccount {
  email?: string;
  name?: string;
  id?: string;
}

export interface AuthSessionResult {
  account: AuthAccount;
  accessToken: string;
}

export interface IAuthProvider {
  signIn(): Promise<AuthSessionResult>;
  signOut(): Promise<void>;
  getAccessToken(): Promise<string>;
  getAccount(): AuthAccount | null;
  isAuthenticated(): Promise<boolean>;
  hydrate(): Promise<void>;
  refreshSession(): Promise<void>;
}
