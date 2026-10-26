import { type RouteConfig, relative } from "@react-router/dev/routes";

// Explicit ids: with relative(), typegen otherwise derives the id from the absolute
// filesystem path, which then ships in the client manifest and differs per machine.
const { index } = relative(import.meta.dirname);

export default [
  index("routes/coin-list.tsx", { id: "coins/coin-list" }),
] satisfies RouteConfig;
