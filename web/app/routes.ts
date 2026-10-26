import { type RouteConfig, route } from "@react-router/dev/routes";
import coinsRoutes from "./features/coins/routes";
import usersRoutes from "./features/users/routes";

export default [
  ...coinsRoutes,
  ...usersRoutes,
  route("*", "not-found.tsx"),
] satisfies RouteConfig;
