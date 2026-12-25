import { ShieldCheckIcon } from 'lucide-react';

export function Brand() {
  return (
    <span className="flex items-center gap-2 font-semibold">
      <ShieldCheckIcon aria-hidden="true" className="size-5 text-brand" />
      Kinetic Shield
    </span>
  );
}
