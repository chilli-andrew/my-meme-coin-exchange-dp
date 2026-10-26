import { api, expectData } from "~/core/api/client";
import type { Route } from "./+types/starting-price";

/**
 * A resource route the Create Coin form loads with a fetcher as the User
 * types. The Price is money maths, so the API works it out.
 */
export async function clientLoader({ request }: Route.ClientLoaderArgs) {
  const search = new URL(request.url).searchParams;
  return expectData(
    api.GET("/api/coins/new/starting-price", {
      params: {
        query: {
          totalSupply: search.get("totalSupply") ?? "",
          startingLiquidity: search.get("startingLiquidity") ?? "",
        },
      },
    }),
  );
}
