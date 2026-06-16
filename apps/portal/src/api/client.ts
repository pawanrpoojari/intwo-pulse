import { acquireApiToken } from "../auth/acquireToken";
import type { ApiProblem } from "./types";

const baseUrl = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5140";

export class ApiError extends Error {
  constructor(
    message: string,
    readonly status: number,
    readonly problem?: ApiProblem,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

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
): Promise<T> {
  const token = await acquireApiToken();
  const response = await fetch(`${baseUrl}${path}`, {
    ...options,
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${token}`,
      ...(options.headers ?? {}),
    },
  });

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

  getUser: (id: string) => apiFetch<import("./types").UserProfile>(`/api/v1/admin/users/${id}`),
  listUsers: (status?: string) => {
    const query = status ? `?status=${encodeURIComponent(status)}` : "";
    return apiFetch<import("./types").UserSummary[]>(`/api/v1/admin/users${query}`);
  },
  approveUser: (id: string) =>
    apiFetch<import("./types").UserSummary>(`/api/v1/admin/users/${id}/approve`, {
      method: "POST",
    }),
  disableUser: (id: string) =>
    apiFetch<import("./types").UserSummary>(`/api/v1/admin/users/${id}/disable`, {
      method: "POST",
    }),
  assignCustomer: (id: string, customerId: string) =>
    apiFetch<import("./types").UserSummary>(`/api/v1/admin/users/${id}/assign-customer`, {
      method: "POST",
      body: JSON.stringify({ customerId }),
    }),
  setLegalEntities: (id: string, legalEntities: string[]) =>
    apiFetch<string[]>(`/api/v1/admin/users/${id}/legal-entities`, {
      method: "PUT",
      body: JSON.stringify({ legalEntities }),
    }),
  setFeatures: (id: string, features: { featureKey: string; isEnabled: boolean }[]) =>
    apiFetch<import("./types").FeatureFlag[]>(`/api/v1/admin/users/${id}/features`, {
      method: "PUT",
      body: JSON.stringify({ features }),
    }),

  listCustomers: () => apiFetch<import("./types").Customer[]>("/api/v1/admin/customers"),
  createCustomer: (name: string, isActive = true) =>
    apiFetch<import("./types").Customer>("/api/v1/admin/customers", {
      method: "POST",
      body: JSON.stringify({ name, isActive }),
    }),
  updateCustomer: (id: string, name: string, isActive: boolean) =>
    apiFetch<import("./types").Customer>(`/api/v1/admin/customers/${id}`, {
      method: "PUT",
      body: JSON.stringify({ name, isActive }),
    }),

  getDynamicsConfigs: (customerId: string) =>
    apiFetch<import("./types").CustomerDynamicsConfig[]>(
      `/api/v1/admin/customers/${customerId}/dynamics-config`,
    ),
  createDynamicsConfig: (
    customerId: string,
    body: {
      entraTenantId: string;
      environmentUrl: string;
      defaultLegalEntity?: string;
      isActive?: boolean;
    },
  ) =>
    apiFetch<import("./types").CustomerDynamicsConfig>(
      `/api/v1/admin/customers/${customerId}/dynamics-config`,
      { method: "POST", body: JSON.stringify(body) },
    ),
  updateDynamicsConfig: (
    customerId: string,
    body: {
      configId: string;
      entraTenantId: string;
      environmentUrl: string;
      defaultLegalEntity?: string;
      adminConsentGranted: boolean;
      isActive: boolean;
    },
  ) =>
    apiFetch<import("./types").CustomerDynamicsConfig>(
      `/api/v1/admin/customers/${customerId}/dynamics-config`,
      { method: "PUT", body: JSON.stringify(body) },
    ),
  getAdminConsentUrl: (customerId: string) =>
    apiFetch<import("./types").AdminConsentUrl>(
      `/api/v1/admin/customers/${customerId}/admin-consent-url`,
    ),
};
