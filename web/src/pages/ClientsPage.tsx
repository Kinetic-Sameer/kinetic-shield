import { EmptyState } from '@/components/layout/EmptyState';
import { PageHeader } from '@/components/layout/PageHeader';

export function ClientsPage() {
  return (
    <>
      <PageHeader title="Clients" />
      <EmptyState title="No clients yet" description="The shops you audit will appear here." />
    </>
  );
}
