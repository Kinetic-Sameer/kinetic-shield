import { XIcon } from 'lucide-react';
import { Dialog } from 'radix-ui';
import type { ComponentProps } from 'react';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';

/*
 * A panel that slides over the page. Radix Dialog handles the accessibility work:
 * it traps focus, closes on Escape, and returns focus to the trigger.
 */
export const Sheet = Dialog.Root;
export const SheetTrigger = Dialog.Trigger;
export const SheetTitle = Dialog.Title;

export function SheetContent({
  className,
  children,
  ...props
}: ComponentProps<typeof Dialog.Content>) {
  return (
    <Dialog.Portal>
      <Dialog.Overlay className="fixed inset-0 z-50 bg-black/50" />
      <Dialog.Content
        className={cn(
          'fixed inset-y-0 left-0 z-50 flex w-72 max-w-[85vw] flex-col gap-4 border-r bg-card p-4 text-card-foreground shadow-lg',
          className,
        )}
        {...props}
      >
        {children}
        <Dialog.Close asChild>
          <Button variant="outline" size="icon" className="absolute top-3 right-3">
            <XIcon aria-hidden="true" />
            <span className="sr-only">Close menu</span>
          </Button>
        </Dialog.Close>
      </Dialog.Content>
    </Dialog.Portal>
  );
}
