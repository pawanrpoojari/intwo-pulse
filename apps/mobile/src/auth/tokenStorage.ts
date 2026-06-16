import * as SecureStore from "expo-secure-store";
import type { AuthAccount } from "./IAuthProvider";

const KEYS = {
  accessToken: "intwo.accessToken",
  refreshToken: "intwo.refreshToken",
  expiresAt: "intwo.expiresAt",
  account: "intwo.account",
} as const;

export interface StoredTokens {
  accessToken: string;
  refreshToken?: string;
  expiresAt?: number;
  account?: AuthAccount;
}

export async function loadTokens(): Promise<StoredTokens | null> {
  const accessToken = await SecureStore.getItemAsync(KEYS.accessToken);
  if (!accessToken) {
    return null;
  }

  const refreshToken = (await SecureStore.getItemAsync(KEYS.refreshToken)) ?? undefined;
  const expiresAtRaw = await SecureStore.getItemAsync(KEYS.expiresAt);
  const accountRaw = await SecureStore.getItemAsync(KEYS.account);

  return {
    accessToken,
    refreshToken,
    expiresAt: expiresAtRaw ? Number(expiresAtRaw) : undefined,
    account: accountRaw ? (JSON.parse(accountRaw) as AuthAccount) : undefined,
  };
}

export async function saveTokens(tokens: StoredTokens): Promise<void> {
  await SecureStore.setItemAsync(KEYS.accessToken, tokens.accessToken);
  if (tokens.refreshToken) {
    await SecureStore.setItemAsync(KEYS.refreshToken, tokens.refreshToken);
  }
  if (tokens.expiresAt) {
    await SecureStore.setItemAsync(KEYS.expiresAt, String(tokens.expiresAt));
  }
  if (tokens.account) {
    await SecureStore.setItemAsync(KEYS.account, JSON.stringify(tokens.account));
  }
}

export async function clearTokens(): Promise<void> {
  await SecureStore.deleteItemAsync(KEYS.accessToken);
  await SecureStore.deleteItemAsync(KEYS.refreshToken);
  await SecureStore.deleteItemAsync(KEYS.expiresAt);
  await SecureStore.deleteItemAsync(KEYS.account);
}
