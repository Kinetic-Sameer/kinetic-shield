import { useApiHealth } from '@/api/health';
import { cn } from '@/lib/utils';

/** One line that says whether the app can reach the API, and whether the API is well. */
export function ApiStatus() {
  const { data, isPending } = useApiHealth();

  let label = 'API unavailable';
  let dot = 'bg-danger';
  if (isPending) {
    label = 'Checking API';
    dot = 'bg-muted-foreground';
  } else if (data?.status === 'Healthy') {
    label = 'API connected';
    dot = 'bg-success';
  } else if (data) {
    label = 'API has a problem';
  }

  return (
    <p role="status" className="flex items-center gap-2 px-3 text-xs text-muted-foreground">
      <span aria-hidden="true" className={cn('size-2 rounded-full', dot)} />
      {label}
    </p>
  );
}
