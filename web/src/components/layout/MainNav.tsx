import { ClipboardListIcon, StoreIcon } from 'lucide-react';
import { NavLink } from 'react-router';
import { cn } from '@/lib/utils';

const links = [
  { to: '/clients', label: 'Clients', icon: StoreIcon },
  { to: '/templates', label: 'Templates', icon: ClipboardListIcon },
];

type MainNavProps = {
  /** Called when a link is chosen, so the mobile menu can close itself. */
  onNavigate?: () => void;
};

export function MainNav({ onNavigate }: MainNavProps) {
  return (
    <nav aria-label="Main">
      <ul className="flex flex-col gap-1">
        {links.map(({ to, label, icon: Icon }) => (
          <li key={to}>
            {/* NavLink also sets aria-current="page" on the active link. */}
            <NavLink
              to={to}
              onClick={onNavigate}
              className={({ isActive }) =>
                cn(
                  'flex items-center gap-3 rounded-md px-3 py-2.5 text-sm font-medium outline-none focus-visible:ring-2 focus-visible:ring-ring',
                  isActive
                    ? 'bg-accent text-accent-foreground'
                    : 'text-secondary-foreground hover:bg-background',
                )
              }
            >
              <Icon aria-hidden="true" className="size-4" />
              {label}
            </NavLink>
          </li>
        ))}
      </ul>
    </nav>
  );
}
