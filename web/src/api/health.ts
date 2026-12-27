import { useQuery } from '@tanstack/react-query';
import { api } from '@/api/client';

/** Asks the API for its health now, and again every minute. */
export function useApiHealth() {
  return useQuery({
    queryKey: ['health'],
    queryFn: async ({ signal }) => {
      const { data, error, response } = await api.GET('/health', { signal });
      // An unhealthy API answers 503 with the same body, so that is an answer and not a failure.
      const health = response.status === 503 ? error : data;
      if (!health) {
        throw new Error(`The API answered with status ${response.status.toString()}.`);
      }
      return health;
    },
    refetchInterval: 60_000,
    retry: false,
  });
}
