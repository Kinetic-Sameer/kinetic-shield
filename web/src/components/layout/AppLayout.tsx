import { MenuIcon } from 'lucide-react';
import { useState } from 'react';
import { Outlet } from 'react-router';
import { ApiStatus } from '@/components/layout/ApiStatus';
import { Brand } from '@/components/layout/Brand';
import { MainNav } from '@/components/layout/MainNav';
import { UserMenu } from '@/components/layout/UserMenu';
import { Button } from '@/components/ui/button';
import { Sheet, SheetContent, SheetTitle, SheetTrigger } from '@/components/ui/sheet';

/** The frame around every signed-in page: a sidebar on wide screens, a top bar and menu on phones. */
export function AppLayout() {
  return (
    <div className="flex min-h-dvh flex-col md:flex-row">
      <a
        href="#main"
        className="sr-only rounded-md bg-primary px-4 py-2 text-sm font-semibold text-primary-foreground focus:not-sr-only focus:absolute focus:top-2 focus:left-2 focus:z-50"
      >
        Skip to content
      </a>

      <aside className="sticky top-0 hidden h-dvh w-56 shrink-0 flex-col gap-6 border-r bg-card p-4 md:flex">
        <Brand />
        <MainNav />
        <div className="mt-auto flex flex-col gap-4 border-t pt-4">
          <ApiStatus />
          <UserMenu />
        </div>
      </aside>

      <header className="sticky top-0 z-10 flex items-center justify-between border-b bg-card px-4 py-3 md:hidden">
        <Brand />
        <MobileMenu />
      </header>

      <main id="main" tabIndex={-1} className="min-w-0 flex-1 p-4 outline-none md:p-8">
        <Outlet />
      </main>
    </div>
  );
}

function MobileMenu() {
  const [open, setOpen] = useState(false);

  return (
    <Sheet open={open} onOpenChange={setOpen}>
      <SheetTrigger asChild>
        <Button variant="outline" size="icon">
          <MenuIcon aria-hidden="true" />
          <span className="sr-only">Open menu</span>
        </Button>
      </SheetTrigger>
      <SheetContent aria-describedby={undefined}>
        <SheetTitle className="py-2">
          <Brand />
        </SheetTitle>
        <MainNav
          onNavigate={() => {
            setOpen(false);
          }}
        />
        <div className="mt-auto flex flex-col gap-4 border-t pt-4">
          <ApiStatus />
          <UserMenu />
        </div>
      </SheetContent>
    </Sheet>
  );
}
