import { API_BASE_URL } from "../auth/authConfig";
import type { IAuthProvider } from "../auth/IAuthProvider";
import { authProvider } from "../auth/ExpoAuthSessionProvider";
import {
  AccessDeniedError,
  ApiError,
  type ApiProblem,
  type CreatePurchaseRequisitionLineRequest,
  type CreatePurchaseRequisitionRequest,
  type MetadataItem,
  type PurchaseRequisition,
  type PurchaseRequisitionLine,
  type PurchaseRequisitionSummary,
  type UpdatePurchaseRequisitionLineRequest,
  type UpdatePurchaseRequisitionRequest,
  type UserProfile,
  type WorkflowActionResult,
} from "./types";

async function parseProblem(response: Response): Promise<ApiProblem | undefined> {
  try {
    return (await response.json()) as ApiProblem;
  } catch {
    return undefined;
  }
}

function buildQuery(params: Record<string, string | undefined>): string {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value) {
      search.set(key, value);
    }
  }
  const qs = search.toString();
  return qs ? `?${qs}` : "";
}

const REQUEST_TIMEOUT_MS = 12_000;

function isFetchAborted(error: unknown): boolean {
  if (error instanceof Error && error.name === "AbortError") {
    return true;
  }

  const message = error instanceof Error ? error.message.toLowerCase() : String(error).toLowerCase();
  return message.includes("abort") || message.includes("cancel");
}

async function fetchWithTimeout(url: string, options: RequestInit): Promise<Response> {
  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), REQUEST_TIMEOUT_MS);
  try {
    return await fetch(url, { ...options, signal: controller.signal });
  } catch (error) {
    if (isFetchAborted(error)) {
      throw new ApiError(
        `Could not reach the API at ${API_BASE_URL}. Make sure the API is running (dotnet run --urls "http://0.0.0.0:5140") and your phone is on the same Wi-Fi.`,
        0,
      );
    }
    throw error;
  } finally {
    clearTimeout(timeout);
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

  const response = await fetchWithTimeout(`${API_BASE_URL}${path}`, {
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
  getProfile: () => apiFetch<UserProfile>("/api/v1/me/profile"),
  register: () => apiFetch<UserProfile>("/api/v1/me/register", { method: "POST" }),

  listPurchaseRequisitions: (params: {
    status?: string;
    search?: string;
    legalEntity?: string;
  }) =>
    apiFetch<PurchaseRequisitionSummary[]>(
      `/api/v1/purchase-requisitions${buildQuery(params)}`,
    ),

  getPurchaseRequisition: (id: string) =>
    apiFetch<PurchaseRequisition>(`/api/v1/purchase-requisitions/${id}`),

  createPurchaseRequisition: (body: CreatePurchaseRequisitionRequest) =>
    apiFetch<PurchaseRequisition>("/api/v1/purchase-requisitions", {
      method: "POST",
      body: JSON.stringify(body),
    }),

  updatePurchaseRequisition: (id: string, body: UpdatePurchaseRequisitionRequest) =>
    apiFetch<PurchaseRequisition>(`/api/v1/purchase-requisitions/${id}`, {
      method: "PUT",
      body: JSON.stringify(body),
    }),

  listLines: (id: string) =>
    apiFetch<PurchaseRequisitionLine[]>(`/api/v1/purchase-requisitions/${id}/lines`),

  addLine: (id: string, body: CreatePurchaseRequisitionLineRequest) =>
    apiFetch<PurchaseRequisitionLine>(`/api/v1/purchase-requisitions/${id}/lines`, {
      method: "POST",
      body: JSON.stringify(body),
    }),

  updateLine: (id: string, lineId: string, body: UpdatePurchaseRequisitionLineRequest) =>
    apiFetch<PurchaseRequisitionLine>(
      `/api/v1/purchase-requisitions/${id}/lines/${lineId}`,
      { method: "PUT", body: JSON.stringify(body) },
    ),

  deleteLine: (id: string, lineId: string) =>
    apiFetch<void>(`/api/v1/purchase-requisitions/${id}/lines/${lineId}`, {
      method: "DELETE",
    }),

  submitPurchaseRequisition: (id: string, comment?: string) =>
    apiFetch<WorkflowActionResult>(`/api/v1/purchase-requisitions/${id}/submit`, {
      method: "POST",
      body: JSON.stringify({ comment: comment ?? null }),
    }),

  getCategories: () =>
    apiFetch<MetadataItem[]>("/api/v1/purchase-requisitions/metadata/categories"),
  getUnits: () => apiFetch<MetadataItem[]>("/api/v1/purchase-requisitions/metadata/units"),
  getCurrencies: () =>
    apiFetch<MetadataItem[]>("/api/v1/purchase-requisitions/metadata/currencies"),
  getVendors: () => apiFetch<MetadataItem[]>("/api/v1/purchase-requisitions/metadata/vendors"),
};
