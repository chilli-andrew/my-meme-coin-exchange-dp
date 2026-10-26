import {
  api,
  expectData,
  submitted,
  type FieldErrors,
} from "~/core/api/client";
import { OrderHistory, OrderPanel } from "~/features/orders";
import { PriceChart } from "../components/price-chart";
import type { Route } from "./+types/coin";

export function meta({ loaderData }: Route.MetaArgs) {
  return [
    {
      title: `${loaderData.coin.name} (${loaderData.coin.ticker}) · Meme Coin Exchange`,
    },
  ];
}

/**
 * An unknown ticker is a 404, which the root error boundary shows as the
 * not-found page. `?range=` goes to the API as it is: the API reads it.
 */
export async function clientLoader({
  request,
  params,
}: Route.ClientLoaderArgs) {
  const range = new URL(request.url).searchParams.get("range") ?? undefined;
  return expectData(
    api.GET("/api/coins/{ticker}", {
      params: { path: { ticker: params.ticker }, query: { range } },
    }),
  );
}

/**
 * Places a Buy or a Sell. Every rule lives in the API; this reads the form and
 * hands back the rejection, if any. An accepted Order answers a fresh, empty
 * `errors`, not `null`: the Order form spots a new result by object identity,
 * so two Orders in a row would otherwise look like one and it would not clear
 * the amount the second time.
 */
export async function clientAction({
  request,
  params,
}: Route.ClientActionArgs): Promise<{ errors: FieldErrors }> {
  const form = await request.formData();
  const result = await submitted(
    api.POST("/api/coins/{ticker}/orders", {
      params: { path: { ticker: params.ticker } },
      body: { side: fieldOf(form, "side"), amount: fieldOf(form, "amount") },
    }),
  );
  return { errors: result.ok ? {} : result.errors };
}

function fieldOf(form: FormData, name: string): string {
  const value = form.get(name);
  return typeof value === "string" ? value : "";
}

export default function CoinPage({
  loaderData,
  actionData,
}: Route.ComponentProps) {
  const { coin, creator, price, rand, holding, chart, history } = loaderData;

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
      {coin.delistedAt !== null && (
        <p
          role="status"
          className="mt-6 rounded-md border border-destructive/50 bg-destructive/10 px-4 py-3 text-sm"
        >
          <span className="font-medium">Delisted</span> on {coin.delistedAt}.{" "}
          {coin.ticker} can no longer be Bought or Sold, and its Price stopped
          moving then.
        </p>
      )}
      <p className="mt-6">
        <span className="text-sm text-muted-foreground">Price</span>
        <span className="block text-3xl font-semibold">{price}</span>
      </p>

      <PriceChart chart={chart} />

      <div className="mt-8 grid items-start gap-8 md:grid-cols-[1fr_20rem]">
        <section className="md:order-last">
          <OrderPanel
            ticker={coin.ticker}
            rand={rand}
            holding={holding}
            result={actionData?.errors}
            delistedError={coin.delistedError}
          />
        </section>

        <section>
          <h2 className="text-lg font-semibold">Recent Orders</h2>
          {history.rows.length === 0 ? (
            <p className="mt-2 text-sm text-muted-foreground">
              Nobody has placed an Order on this Coin.
            </p>
          ) : (
            <div className="mt-2">
              <OrderHistory history={history} />
            </div>
          )}
        </section>
      </div>
    </main>
  );
}
