import { API_BASE_URL } from "../auth/authConfig";
import type { IAuthProvider } from "../auth/IAuthProvider";
import { authProvider } from "../auth/ExpoAuthSessionProvider";
import { AccessDeniedError, ApiError, type ApiProblem } from "./types";

async function parseProblem(response: Response): Promise<ApiProblem | undefined> {
  try {
    return (await response.json()) as ApiProblem;
  } catch {
    return undefined;
  }
}

export async function apiFetch<T>(
  path: string,
  options: RequestInit = {},
  auth: IAuthProvider = authProvider,
  retried = false,
): Promise<T> {
  let token: string;
  try {
    token = await auth.getAccessToken();
  } catch {
    throw new AccessDeniedError("Please sign in to continue.");
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${token}`,
      ...(options.headers ?? {}),
    },
  });

  if (response.status === 401 && !retried) {
    try {
      await auth.refreshSession();
    } catch {
      throw new AccessDeniedError("Your session expired. Please sign in again.");
    }
    return apiFetch<T>(path, options, auth, true);
  }

  if (response.status === 403) {
    const problem = await parseProblem(response);
    throw new AccessDeniedError(
      problem?.detail ??
        problem?.title ??
        "You do not have access to this feature.",
    );
  }

  if (!response.ok) {
    const problem = await parseProblem(response);
    throw new ApiError(
      problem?.detail ?? problem?.title ?? `Request failed (${response.status})`,
      response.status,
      problem,
    );
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

export const api = {
  getProfile: () => apiFetch<import("./types").UserProfile>("/api/v1/me/profile"),
  register: () =>
    apiFetch<import("./types").UserProfile>("/api/v1/me/register", { method: "POST" }),
};
