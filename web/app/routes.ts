import { type RouteConfig, route } from "@react-router/dev/routes";
import adminRoutes from "./features/admin/routes";
import coinsRoutes from "./features/coins/routes";
import usersRoutes from "./features/users/routes";

export default [
  ...coinsRoutes,
  ...usersRoutes,
  ...adminRoutes,
  route("*", "not-found.tsx"),
] satisfies RouteConfig;
