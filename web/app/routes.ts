import { type RouteConfig, route } from "@react-router/dev/routes";
import coinsRoutes from "./features/coins/routes";
import ordersRoutes from "./features/orders/routes";
import usersRoutes from "./features/users/routes";

export default [
  ...coinsRoutes,
  ...ordersRoutes,
  ...usersRoutes,
  route("*", "not-found.tsx"),
] satisfies RouteConfig;
