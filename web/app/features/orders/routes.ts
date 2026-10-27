import { type RouteConfig, relative } from "@react-router/dev/routes";

// Explicit ids: with relative(), typegen otherwise derives the id from the absolute
// filesystem path, which then ships in the client manifest and differs per machine.
const { route } = relative(import.meta.dirname);

// A leaf inside the `coins` subtree plus a disjoint `/orders`: a fragment declares
// the full paths it owns, so the URL surface does not partition by feature.
export default [
  route("coins/:ticker/quote", "routes/quote.ts", { id: "orders/quote" }),
  route("orders", "routes/your-orders.tsx", { id: "orders/your-orders" }),
] satisfies RouteConfig;
