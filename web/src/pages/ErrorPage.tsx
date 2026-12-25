import { PageHeader } from '@/components/layout/PageHeader';
import { Button } from '@/components/ui/button';

/** Replaces React Router's default error screen, which shows the error's stack trace to the user. */
export function ErrorPage() {
  return (
    <main className="p-4 md:p-8">
      <PageHeader title="Something went wrong" />
      <p className="mb-6 text-muted-foreground">Reload the page to try again.</p>
      <Button
        onClick={() => {
          window.location.reload();
        }}
      >
        Reload
      </Button>
    </main>
  );
}
