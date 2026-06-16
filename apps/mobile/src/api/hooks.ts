import { useQuery } from "@tanstack/react-query";
import { ApiError, api } from "./client";

export function useProfile(enabled = true) {
  return useQuery({
    queryKey: ["profile"],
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
