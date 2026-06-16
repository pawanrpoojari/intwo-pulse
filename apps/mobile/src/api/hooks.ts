import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "./client";
import { ApiError } from "./types";
import { queryClient } from "./ApiProvider";

export function useProfile(enabled = true) {
  return useQuery({
    queryKey: ["profile"],
    queryFn: () => api.getProfile(),
    enabled,
    retry: false,
    staleTime: 60_000,
  });
}

export async function fetchProfile() {
  return queryClient.fetchQuery({
    queryKey: ["profile"],
    queryFn: () => api.getProfile(),
    staleTime: 60_000,
  });
}

export function prefetchProfile() {
  return queryClient.prefetchQuery({
    queryKey: ["profile"],
    queryFn: () => api.getProfile(),
    staleTime: 60_000,
  });
}

export function useRegisterMutation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: () => api.register(),
    onSuccess: (profile) => {
      queryClient.setQueryData(["profile"], profile);
    },
  });
}

export function usePurchaseRequisitions(params: {
  status?: string;
  search?: string;
  legalEntity?: string;
}) {
  return useQuery({
    queryKey: ["purchase-requisitions", params],
    queryFn: () => api.listPurchaseRequisitions(params),
  });
}

export function usePurchaseRequisition(id: string) {
  return useQuery({
    queryKey: ["purchase-requisition", id],
    queryFn: () => api.getPurchaseRequisition(id),
    enabled: Boolean(id),
  });
}

export function usePrMetadata() {
  return useQuery({
    queryKey: ["pr-metadata"],
    queryFn: async () => {
      const [categories, units, currencies, vendors] = await Promise.all([
        api.getCategories(),
        api.getUnits(),
        api.getCurrencies(),
        api.getVendors(),
      ]);
      return { categories, units, currencies, vendors };
    },
    staleTime: 5 * 60_000,
  });
}

export function useUpdatePurchaseRequisition(id: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: Parameters<typeof api.updatePurchaseRequisition>[1]) =>
      api.updatePurchaseRequisition(id, body),
    onSuccess: (data) => {
      queryClient.setQueryData(["purchase-requisition", id], data);
      void queryClient.invalidateQueries({ queryKey: ["purchase-requisitions"] });
    },
  });
}

export function useSubmitPurchaseRequisition(id: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (comment?: string) => api.submitPurchaseRequisition(id, comment),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["purchase-requisition", id] });
      void queryClient.invalidateQueries({ queryKey: ["purchase-requisitions"] });
    },
  });
}

export function useAddLine(id: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: Parameters<typeof api.addLine>[1]) => api.addLine(id, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["purchase-requisition", id] });
      void queryClient.invalidateQueries({ queryKey: ["purchase-requisitions"] });
    },
  });
}

export function useUpdateLine(id: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({
      lineId,
      body,
    }: {
      lineId: string;
      body: Parameters<typeof api.updateLine>[2];
    }) => api.updateLine(id, lineId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["purchase-requisition", id] });
      void queryClient.invalidateQueries({ queryKey: ["purchase-requisitions"] });
    },
  });
}

export function useDeleteLine(id: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (lineId: string) => api.deleteLine(id, lineId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["purchase-requisition", id] });
      void queryClient.invalidateQueries({ queryKey: ["purchase-requisitions"] });
    },
  });
}

export function useCreatePurchaseRequisition() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: Parameters<typeof api.createPurchaseRequisition>[0]) =>
      api.createPurchaseRequisition(body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["purchase-requisitions"] });
    },
  });
}

export function isProfileNotFound(error: unknown): boolean {
  return error instanceof ApiError && error.status === 404;
}
