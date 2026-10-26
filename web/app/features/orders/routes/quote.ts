import { api, submitted } from "~/core/api/client";
import type { Route } from "./+types/quote";

/**
 * A resource route the Order form loads with a fetcher as the User types:
 * `?side=buy&amount=<Rand>` or `?side=sell&amount=<Coins>`. It answers what
 * the Order would give and get and the Price after it, or the rejection the
 * Order would get, worded by the API.
 */
export async function clientLoader({
  request,
  params,
}: Route.ClientLoaderArgs) {
  const search = new URL(request.url).searchParams;
  return submitted(
    api.GET("/api/coins/{ticker}/quote", {
      params: {
        path: { ticker: params.ticker },
        query: {
          side: search.get("side") ?? "",
          amount: search.get("amount") ?? "",
        },
      },
    }),
  );
}
