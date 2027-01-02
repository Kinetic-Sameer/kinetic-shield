import { LogOutIcon } from 'lucide-react';
import { useState } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '@/auth/AuthContext';
import { Button } from '@/components/ui/button';

/** Who is signed in, and a button to sign out. */
export function UserMenu() {
  const { session, signOut } = useAuth();
  const navigate = useNavigate();
  const [failed, setFailed] = useState(false);

  if (session.status !== 'signed-in') {
    return null;
  }
  const { displayName, roles } = session.user;

  async function leave() {
    setFailed(false);
    if (await signOut()) {
      // Without the page they were on, because the next person to sign in may be someone else.
      await navigate('/login', { replace: true, state: null });
    } else {
      setFailed(true);
    }
  }

  return (
    <div>
      <div className="flex items-center gap-2">
        <span
          aria-hidden="true"
          className="grid size-9 shrink-0 place-items-center rounded-full bg-accent text-xs font-semibold text-accent-foreground"
        >
          {displayName.slice(0, 2).toUpperCase()}
        </span>
        <div className="min-w-0 flex-1">
          <p className="truncate text-sm font-semibold">{displayName}</p>
          <p className="truncate text-xs text-muted-foreground">{roles.join(', ')}</p>
        </div>
        <Button variant="outline" size="icon" onClick={() => void leave()}>
          <LogOutIcon aria-hidden="true" />
          <span className="sr-only">Sign out</span>
        </Button>
      </div>
      <p role="alert" className="text-xs text-danger">
        {failed && 'You are still signed in. Check your connection and try again.'}
      </p>
    </div>
  );
}
