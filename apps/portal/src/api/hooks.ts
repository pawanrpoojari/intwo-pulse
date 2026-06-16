import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ApiError, api } from "./client";

export const queryKeys = {
  profile: ["profile"] as const,
  users: (status?: string) => ["users", status ?? "all"] as const,
  user: (id: string) => ["user", id] as const,
  customers: ["customers"] as const,
  dynamicsConfigs: (customerId: string) => ["dynamics-config", customerId] as const,
};

export function useProfile(enabled = true) {
  return useQuery({
    queryKey: queryKeys.profile,
    queryFn: async () => {
      try {
        return await api.getProfile();
      } catch (error) {
        if (error instanceof ApiError && error.status === 404) {
          return api.register();
        }
        throw error;
      }
    },
    enabled,
    retry: false,
  });
}

export function useUser(userId: string | undefined) {
  return useQuery({
    queryKey: queryKeys.user(userId ?? ""),
    queryFn: () => api.getUser(userId!),
    enabled: Boolean(userId),
  });
}

export function useUsers(status?: string) {
  return useQuery({
    queryKey: queryKeys.users(status),
    queryFn: () => api.listUsers(status),
  });
}

export function useCustomers() {
  return useQuery({
    queryKey: queryKeys.customers,
    queryFn: () => api.listCustomers(),
  });
}

export function useDynamicsConfigs(customerId: string | undefined) {
  return useQuery({
    queryKey: queryKeys.dynamicsConfigs(customerId ?? ""),
    queryFn: () => api.getDynamicsConfigs(customerId!),
    enabled: Boolean(customerId),
  });
}

export function useApproveUser() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (userId: string) => api.approveUser(userId),
    onSuccess: (_, userId) => {
      void qc.invalidateQueries({ queryKey: ["users"] });
      void qc.invalidateQueries({ queryKey: queryKeys.user(userId) });
    },
  });
}

export function useDisableUser() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: (userId: string) => api.disableUser(userId),
    onSuccess: (_, userId) => {
      void qc.invalidateQueries({ queryKey: ["users"] });
      void qc.invalidateQueries({ queryKey: queryKeys.user(userId) });
    },
  });
}

export function useAssignCustomer() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ userId, customerId }: { userId: string; customerId: string }) =>
      api.assignCustomer(userId, customerId),
    onSuccess: (_, vars) => {
      void qc.invalidateQueries({ queryKey: ["users"] });
      void qc.invalidateQueries({ queryKey: queryKeys.user(vars.userId) });
    },
  });
}

export function useSetLegalEntities() {
  return useMutation({
    mutationFn: ({ userId, legalEntities }: { userId: string; legalEntities: string[] }) =>
      api.setLegalEntities(userId, legalEntities),
  });
}

export function useSetFeatures() {
  return useMutation({
    mutationFn: ({
      userId,
      features,
    }: {
      userId: string;
      features: { featureKey: string; isEnabled: boolean }[];
    }) => api.setFeatures(userId, features),
  });
}

export function useCreateCustomer() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({ name, isActive }: { name: string; isActive?: boolean }) =>
      api.createCustomer(name, isActive),
    onSuccess: () => void qc.invalidateQueries({ queryKey: queryKeys.customers }),
  });
}

export function useUpdateCustomer() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({
      customerId,
      name,
      isActive,
    }: {
      customerId: string;
      name: string;
      isActive: boolean;
    }) => api.updateCustomer(customerId, name, isActive),
    onSuccess: () => void qc.invalidateQueries({ queryKey: queryKeys.customers }),
  });
}

export function useCreateDynamicsConfig() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({
      customerId,
      ...body
    }: {
      customerId: string;
      entraTenantId: string;
      environmentUrl: string;
      defaultLegalEntity?: string;
      isActive?: boolean;
    }) => api.createDynamicsConfig(customerId, body),
    onSuccess: (_, vars) =>
      void qc.invalidateQueries({ queryKey: queryKeys.dynamicsConfigs(vars.customerId) }),
  });
}

export function useUpdateDynamicsConfig() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: ({
      customerId,
      ...body
    }: {
      customerId: string;
      configId: string;
      entraTenantId: string;
      environmentUrl: string;
      defaultLegalEntity?: string;
      adminConsentGranted: boolean;
      isActive: boolean;
    }) => api.updateDynamicsConfig(customerId, body),
    onSuccess: (_, vars) =>
      void qc.invalidateQueries({ queryKey: queryKeys.dynamicsConfigs(vars.customerId) }),
  });
}

export function useAdminConsentUrl() {
  return useMutation({
    mutationFn: (customerId: string) => api.getAdminConsentUrl(customerId),
  });
}
