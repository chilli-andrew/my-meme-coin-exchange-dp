import { href, Link } from "react-router";
import { api, expectData } from "~/core/api/client";
import {
  Table,
  TBody,
  Td,
  Th,
  THead,
  Tr,
} from "~/core/components/ui/table";
import type { Route } from "./+types/portfolio";

export function meta(_: Route.MetaArgs) {
  return [{ title: "Portfolio · Meme Coin Exchange" }];
}

/**
 * The current User's Rand and Coin Holdings, largest value first, each
 * valued at the Coin's current Price and its share of the total.
 */
export async function clientLoader() {
  return expectData(api.GET("/api/portfolio"));
}

export default function Portfolio({ loaderData }: Route.ComponentProps) {
  const { rand, holdings, total } = loaderData;

  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <h1 className="text-2xl font-semibold">Portfolio</h1>
      <dl className="mt-6 grid max-w-xs grid-cols-2 gap-2">
        <dt className="text-muted-foreground">Rand</dt>
        <dd className="text-right tabular-nums">{rand}</dd>
      </dl>

      <h2 className="mt-8 text-lg font-semibold">Coins</h2>
      {holdings.length === 0 ? (
        <p className="mt-2 text-sm text-muted-foreground">
          You don&apos;t hold any Coins yet.{" "}
          <Link to={href("/")} className="text-foreground hover:underline">
            Find one on the Exchange
          </Link>
          .
        </p>
      ) : (
        <Table className="mt-2">
          <THead>
            <Tr>
              <Th>
                <span className="sr-only">Emoji</span>
              </Th>
              <Th>Coin</Th>
              <Th numeric>Amount</Th>
              <Th numeric>Value</Th>
              <Th numeric>Share</Th>
            </Tr>
          </THead>
          <TBody>
            {holdings.map((holding) => (
              <Tr key={holding.ticker}>
                <Td className="text-xl">{holding.emoji}</Td>
                <Td>
                  <Link
                    to={href("/coins/:ticker", { ticker: holding.ticker })}
                    className="font-medium hover:underline"
                  >
                    {holding.name}
                  </Link>{" "}
                  <span className="text-muted-foreground">
                    {holding.ticker}
                  </span>
                </Td>
                <Td numeric>{holding.amount}</Td>
                <Td numeric>{holding.value}</Td>
                <Td numeric>{holding.share}</Td>
              </Tr>
            ))}
          </TBody>
        </Table>
      )}

      <p className="mt-8">
        <span className="text-sm text-muted-foreground">Total value</span>
        <span className="block text-3xl font-semibold tabular-nums">
          {total}
        </span>
      </p>
    </main>
  );
}
