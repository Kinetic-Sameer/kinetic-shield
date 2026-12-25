import { Link } from 'react-router';
import { PageHeader } from '@/components/layout/PageHeader';
import { Button } from '@/components/ui/button';

export function NotFoundPage() {
  return (
    <>
      <PageHeader title="Page not found" />
      <p className="mb-6 text-muted-foreground">Check the address, or go back to your clients.</p>
      <Button asChild>
        <Link to="/clients">Go to clients</Link>
      </Button>
    </>
  );
}
