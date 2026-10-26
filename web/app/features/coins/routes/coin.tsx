import { api, expectData } from "~/core/api/client";
import type { Route } from "./+types/coin";

export function meta({ loaderData }: Route.MetaArgs) {
  return [
    {
      title: `${loaderData.coin.name} (${loaderData.coin.ticker}) · Meme Coin Exchange`,
    },
  ];
}

/** An unknown ticker is a 404, which the root error boundary shows as the not-found page. */
export async function clientLoader({ params }: Route.ClientLoaderArgs) {
  return expectData(
    api.GET("/api/coins/{ticker}", {
      params: { path: { ticker: params.ticker } },
    }),
  );
}

export default function CoinPage({ loaderData }: Route.ComponentProps) {
  const { coin, creator, price } = loaderData;

  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <div className="flex items-center gap-4">
        <span className="text-5xl" aria-hidden>
          {coin.emoji}
        </span>
        <div>
          <h1 className="text-2xl font-semibold">
            {coin.name}{" "}
            <span className="text-muted-foreground">{coin.ticker}</span>
          </h1>
          <p className="text-sm text-muted-foreground">Created by @{creator}</p>
        </div>
      </div>
      <p className="mt-6">
        <span className="text-sm text-muted-foreground">Price</span>
        <span className="block text-3xl font-semibold">{price}</span>
      </p>
    </main>
  );
}
