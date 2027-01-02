import { OctagonAlertIcon } from 'lucide-react';
import { useState, type SubmitEvent } from 'react';
import { Navigate, useLocation, type Location } from 'react-router';
import { useAuth } from '@/auth/AuthContext';
import { SessionPending } from '@/auth/SessionPending';
import { Brand } from '@/components/layout/Brand';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';

export function LoginPage() {
  const { session } = useAuth();
  const state = useLocation().state as { from?: Location } | null;

  if (session.status === 'signed-in') {
    return <Navigate to={state?.from ?? '/clients'} replace />;
  }
  if (session.status !== 'signed-out') {
    return <SessionPending status={session.status} />;
  }

  return (
    <div className="flex min-h-dvh flex-col gap-4 p-4 lg:flex-row lg:p-0">
      <title>Sign in · Kinetic Shield</title>
      <main className="grid place-items-center lg:flex-1">
        <div className="w-full max-w-sm rounded-lg border bg-card p-6 text-card-foreground md:p-9">
          <Brand />
          <h1 className="mt-5 text-2xl font-bold tracking-tight">Sign in</h1>
          <p className="mt-1 mb-5 text-sm text-muted-foreground">
            Auditors and shop owners use the same sign-in.
          </p>
          <LoginForm />
        </div>
      </main>
      <aside className="mx-auto flex w-full max-w-sm flex-col justify-center rounded-lg bg-panel p-6 text-panel-foreground lg:mx-0 lg:w-2/5 lg:max-w-none lg:rounded-none lg:p-14">
        <p className="text-3xl font-bold tracking-tight">
          Know your risks.
          <br />
          Fix what matters.
        </p>
        <p className="mt-4 max-w-md">
          Run a repeatable security health check for a small shop, log every step with evidence, and
          hand the owner a report they can act on.
        </p>
      </aside>
    </div>
  );
}

function LoginForm() {
  const { signIn } = useAuth();
  const [error, setError] = useState<string>();
  const [isPending, setIsPending] = useState(false);

  async function submit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    setIsPending(true);
    setError(undefined);
    // On success the page leaves by itself, because the session changes.
    setError(await signIn(form.get('email') as string, form.get('password') as string));
    setIsPending(false);
  }

  return (
    <form className="flex flex-col gap-4" onSubmit={(event) => void submit(event)}>
      <label className="flex flex-col gap-1.5 text-sm font-medium">
        Email
        <Input type="email" name="email" autoComplete="username" required maxLength={256} />
      </label>
      <label className="flex flex-col gap-1.5 text-sm font-medium">
        Password
        <Input
          type="password"
          name="password"
          autoComplete="current-password"
          required
          aria-invalid={error !== undefined}
        />
      </label>
      {/* Always in the page, because screen readers only announce changes to an alert they know about. */}
      <div role="alert">
        {error && (
          <p className="flex items-center gap-2 rounded-md bg-danger/10 p-3 text-sm text-danger">
            <OctagonAlertIcon aria-hidden="true" className="size-4 shrink-0" />
            {error}
          </p>
        )}
      </div>
      <Button type="submit" disabled={isPending}>
        {isPending ? 'Signing in' : 'Sign in'}
      </Button>
    </form>
  );
}
