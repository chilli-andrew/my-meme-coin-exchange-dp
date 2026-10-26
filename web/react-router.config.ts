import type { Config } from "@react-router/dev/config";

// A single-page app: the ASP.NET Core API owns every rule and every amount,
// and the browser fetches from it in each route's clientLoader or clientAction.
export default {
  ssr: false,
} satisfies Config;
