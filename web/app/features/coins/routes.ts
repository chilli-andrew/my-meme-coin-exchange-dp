import { type RouteConfig, relative } from "@react-router/dev/routes";

// Explicit ids: with relative(), typegen otherwise derives the id from the absolute
// filesystem path, which then ships in the client manifest and differs per machine.
const { index, route } = relative(import.meta.dirname);

export default [
  index("routes/coin-list.tsx", { id: "coins/coin-list" }),
  // Before `coins/:ticker`, though no ticker could be `new` anyway: tickers are uppercase.
  route("coins/new", "routes/create-coin.tsx", { id: "coins/create-coin" }),
  route("coins/new/starting-price", "routes/starting-price.ts", {
    id: "coins/starting-price",
  }),
  route("coins/:ticker", "routes/coin.tsx", { id: "coins/coin" }),
] satisfies RouteConfig;
