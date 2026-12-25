type EmptyStateProps = {
  title: string;
  description: string;
};

/** What a list page shows when it has nothing to list. */
export function EmptyState({ title, description }: EmptyStateProps) {
  return (
    <div className="rounded-lg border bg-card px-4 py-12 text-center text-card-foreground">
      <h2 className="font-semibold">{title}</h2>
      <p className="mt-1 text-sm text-muted-foreground">{description}</p>
    </div>
  );
}
