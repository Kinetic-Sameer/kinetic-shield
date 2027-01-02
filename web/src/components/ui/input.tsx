import type { ComponentProps } from 'react';
import { cn } from '@/lib/utils';

export function Input({ className, ...props }: ComponentProps<'input'>) {
  return (
    <input
      className={cn(
        // 16px text on phones, because iOS zooms in on anything smaller.
        'h-10 w-full rounded-md border bg-card px-3 text-base text-card-foreground outline-none focus-visible:ring-2 focus-visible:ring-ring aria-invalid:border-danger md:text-sm',
        className,
      )}
      {...props}
    />
  );
}
