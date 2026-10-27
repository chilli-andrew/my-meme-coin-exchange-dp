import path from "node:path";
import type { RouteConfig, RouteConfigEntry } from "@react-router/dev/routes";
import { expect, test } from "vitest";
import routes from "./routes";

// Read through the declared type rather than the array literal TypeScript
// infers. A `RouteConfig` is allowed to be a promise, so this is what makes
// awaiting the composed export honest rather than decorative.
const config: RouteConfig = routes;

/**
 * A feature fragment calls `relative(import.meta.dirname)`, so its entries
 * arrive here with an absolute `file`. Without an explicit `id`, React Router
 * derives the id from that path, and this machine's home directory ships in
 * the client manifest — CI and every student's laptop then build differently.
 * Nothing about the failure is visible at the fragment, so it is asserted here,
 * over the composed config, where it bites.
 */
const FEATURE_ROUTE_FILE = /features\/(?<feature>[^/]+)\/routes\/(?<file>[^/]+)$/;

/** Every route the features contribute so far, in the order `routes.ts` spreads them. */
const EXPECTED_FEATURE_ROUTES = [
  // The Coin list is the index route, so it carries no path of its own.
  { path: undefined, id: "coins/coin-list" },
  { path: "coins/new", id: "coins/create-coin" },
  { path: "coins/new/starting-price", id: "coins/starting-price" },
  { path: "coins/:ticker", id: "coins/coin" },
  { path: "coins/:ticker/quote", id: "orders/quote" },
  { path: "orders", id: "orders/your-orders" },
  { path: "portfolio", id: "portfolio/portfolio" },
  { path: "switch-user", id: "users/switch-user" },
  { path: "admin", id: "admin/admin" },
];

/**
 * `relative()` builds `file` with `path.resolve`, which uses the platform's
 * separator — so the same route reads `features/users/routes/…` on a Mac and
 * `features\\users\\routes\\…` on a Windows clone. Match one shape only.
 */
function withSlashes(file: string): string {
  return file.replaceAll("\\", "/");
}

function flatten(entries: RouteConfigEntry[]): RouteConfigEntry[] {
  return entries.flatMap((entry) => [entry, ...flatten(entry.children ?? [])]);
}

async function allRoutes() {
  return flatten(await config);
}

async function featureRoutes() {
  return (await allRoutes()).filter((entry) =>
    FEATURE_ROUTE_FILE.test(withSlashes(entry.file)),
  );
}

test("every route a feature contributes carries an explicit id", async () => {
  const entries = await featureRoutes();

  expect(entries.length).toBeGreaterThan(0);
  for (const entry of entries) {
    const { feature, file } =
      FEATURE_ROUTE_FILE.exec(withSlashes(entry.file))?.groups ?? {};
    expect(entry.id).toBe(`${feature}/${path.parse(file ?? "").name}`);
  }
});

test("the fragments contribute the routes the features own", async () => {
  const entries = await featureRoutes();

  expect(entries.map(({ path, id }) => ({ path, id }))).toEqual(
    EXPECTED_FEATURE_ROUTES,
  );
});

test("the catch-all is owned by no feature, so it takes no explicit id", async () => {
  const catchAll = (await allRoutes()).find((entry) => entry.path === "*");

  expect(catchAll).toMatchObject({ file: "not-found.tsx" });
  expect(catchAll?.id).toBeUndefined();
});
