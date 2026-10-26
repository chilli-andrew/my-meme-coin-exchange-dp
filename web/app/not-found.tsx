// A catch-all page rather than the root error boundary, so the root loader
// still runs and the header shows the current User.
export function meta() {
  return [{ title: "Page not found · Meme Coin Exchange" }];
}

export default function NotFound() {
  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <h1 className="text-2xl font-semibold">404</h1>
      <p className="mt-2 text-muted-foreground">
        The requested page could not be found.
      </p>
    </main>
  );
}
