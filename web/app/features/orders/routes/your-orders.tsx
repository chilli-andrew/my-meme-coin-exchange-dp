import { href, Link } from "react-router";
import { api, expectData } from "~/core/api/client";
import { OrderHistory } from "../components/order-history";
import type { Route } from "./+types/your-orders";

export function meta(_: Route.MetaArgs) {
  return [{ title: "Your Orders · Meme Coin Exchange" }];
}

/** Every Order the current User has placed, newest first. */
export async function clientLoader(_: Route.ClientLoaderArgs) {
  return expectData(api.GET("/api/orders"));
}

export default function YourOrders({ loaderData }: Route.ComponentProps) {
  const { history } = loaderData;

  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <h1 className="text-2xl font-semibold">Your Orders</h1>
      {history.rows.length === 0 ? (
        <p className="mt-6 text-muted-foreground">
          You haven&apos;t placed any Orders yet.{" "}
          <Link to={href("/")} className="text-foreground hover:underline">
            Find a Coin on the Exchange
          </Link>
          .
        </p>
      ) : (
        <div className="mt-6">
          <OrderHistory history={history} />
        </div>
      )}
    </main>
  );
}
