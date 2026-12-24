type PageHeaderProps = {
  title: string;
};

/** The page's main heading. Also sets the browser tab title, which React moves into the head. */
export function PageHeader({ title }: PageHeaderProps) {
  return (
    <>
      <title>{`${title} · Kinetic Shield`}</title>
      <h1 className="mb-6 text-2xl font-bold tracking-tight">{title}</h1>
    </>
  );
}
