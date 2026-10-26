import { type RouteConfig, relative } from "@react-router/dev/routes";

// Explicit ids: with relative(), typegen otherwise derives the id from the absolute
// filesystem path, which then ships in the client manifest and differs per machine.
const { route } = relative(import.meta.dirname);

export default [
  route("switch-user", "routes/switch-user.ts", { id: "users/switch-user" }),
] satisfies RouteConfig;
