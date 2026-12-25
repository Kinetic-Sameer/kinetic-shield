import { EmptyState } from '@/components/layout/EmptyState';
import { PageHeader } from '@/components/layout/PageHeader';

export function TemplatesPage() {
  return (
    <>
      <PageHeader title="Checklist templates" />
      <EmptyState
        title="No templates yet"
        description="The checklists you use for audits will appear here."
      />
    </>
  );
}
