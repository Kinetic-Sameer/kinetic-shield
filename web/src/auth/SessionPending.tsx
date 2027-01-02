import { useAuth } from '@/auth/AuthContext';
import { PageHeader } from '@/components/layout/PageHeader';
import { Button } from '@/components/ui/button';

/** What to show while it is not known whether the user is signed in. */
export function SessionPending({ status }: { status: 'loading' | 'unavailable' }) {
  const { retry } = useAuth();

  if (status === 'loading') {
    return (
      <p role="status" className="grid min-h-dvh place-items-center text-sm text-muted-foreground">
        Loading
      </p>
    );
  }

  return (
    <main className="p-4 md:p-8">
      <PageHeader title="Kinetic Shield cannot be reached" />
      <p className="mb-6 text-muted-foreground">Check your connection, then try again.</p>
      <Button onClick={retry}>Try again</Button>
    </main>
  );
}
