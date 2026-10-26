import {
  href,
  isRouteErrorResponse,
  Link,
  Links,
  Meta,
  NavLink,
  Outlet,
  Scripts,
  ScrollRestoration,
  useRouteLoaderData,
} from "react-router";

import type { Route } from "./+types/root";
import { api, expectData } from "./core/api/client";
import { UserSwitcher } from "./features/users";
import "./app.css";

export async function clientLoader() {
  const [currentUser, users] = await Promise.all([
    expectData(api.GET("/api/users/current")),
    expectData(api.GET("/api/users")),
  ]);
  return { currentUser, users };
}

// Shown while the first clientLoader runs, before there is a current User.
export function HydrateFallback() {
  return null;
}

export function Layout({ children }: { children: React.ReactNode }) {
  // Read here rather than in App so error pages keep the header too.
  const data = useRouteLoaderData<typeof clientLoader>("root");

  return (
    <html lang="en">
      <head>
        <meta charSet="utf-8" />
        <meta name="viewport" content="width=device-width, initial-scale=1" />
        <Meta />
        <Links />
      </head>
      <body>
        <header className="border-b">
          <div className="mx-auto flex max-w-5xl items-center justify-between gap-4 px-4 py-3">
            <nav className="flex items-center gap-6 text-sm">
              <Link to={href("/")} className="text-base font-semibold">
                Meme Coin Exchange
              </Link>
              <NavLink to={href("/")} end className={navLinkClassName}>
                Exchange
              </NavLink>
              <NavLink to="/portfolio" className={navLinkClassName}>
                Portfolio
              </NavLink>
              <NavLink to="/orders" className={navLinkClassName}>
                Your Orders
              </NavLink>
              <NavLink to={href("/coins/new")} className={navLinkClassName}>
                Create Coin
              </NavLink>
              {data?.currentUser.isAdmin === true && (
                <NavLink to="/admin" className={navLinkClassName}>
                  Admin
                </NavLink>
              )}
            </nav>
            {data && (
              <UserSwitcher currentUser={data.currentUser} users={data.users} />
            )}
          </div>
        </header>
        {children}
        <ScrollRestoration />
        <Scripts />
      </body>
    </html>
  );
}

function navLinkClassName({ isActive }: { isActive: boolean }) {
  return isActive
    ? "text-foreground"
    : "text-muted-foreground hover:text-foreground";
}

export default function App() {
  return <Outlet />;
}

export function ErrorBoundary({ error }: Route.ErrorBoundaryProps) {
  let message = "Oops!";
  let details = "Something went wrong.";
  let stack: string | undefined;

  if (isRouteErrorResponse(error)) {
    message = error.status === 404 ? "404" : "Error";
    details =
      error.status === 404
        ? "The requested page could not be found."
        : error.statusText || details;
  } else if (import.meta.env.DEV && error && error instanceof Error) {
    details = error.message;
    stack = error.stack;
  }

  return (
    <main className="pt-16 p-4 container mx-auto">
      <h1>{message}</h1>
      <p>{details}</p>
      {stack && (
        <pre className="w-full p-4 overflow-x-auto">
          <code>{stack}</code>
        </pre>
      )}
    </main>
  );
}
