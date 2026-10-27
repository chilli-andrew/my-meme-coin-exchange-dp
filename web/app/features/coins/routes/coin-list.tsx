import { href, Link } from "react-router";
import {
  Table,
  TBody,
  Td,
  Th,
  THead,
  Tr,
} from "~/core/components/ui/table";
import { api, expectData } from "~/core/api/client";
import type { Route } from "./+types/coin-list";

const TAGLINE = "Buy and Sell pretend meme Coins for pretend Rand.";

export function meta() {
  return [{ title: "Exchange · Meme Coin Exchange" }];
}

/**
 * Every listed Coin, sorted by `?sort=<column>&dir=asc|desc`. The API owns the
 * columns, the fallbacks and the tie-break, so `?sort=` and `?dir=` go to it as
 * they are, and it answers the ordering it actually used.
 */
export async function clientLoader({ request }: Route.ClientLoaderArgs) {
  const search = new URL(request.url).searchParams;
  return expectData(
    api.GET("/api/coins", {
      params: {
        query: {
          sort: search.get("sort") ?? undefined,
          dir: search.get("dir") ?? undefined,
        },
      },
    }),
  );
}

export default function CoinList({ loaderData }: Route.ComponentProps) {
  const { sort, dir, columns, coins } = loaderData;

  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <p className="text-lg">{TAGLINE}</p>
      <Table className="mt-6">
        <THead>
          <Tr>
            {columns.map((column) => {
              const active = column.sort === sort;
              const nextDir = active && dir === "asc" ? "desc" : "asc";
              return (
                <Th
                  key={column.sort}
                  numeric={column.numeric}
                  aria-sort={
                    active
                      ? dir === "asc"
                        ? "ascending"
                        : "descending"
                      : undefined
                  }
                >
                  <Link
                    to={`?sort=${column.sort}&dir=${nextDir}`}
                    className="hover:text-foreground"
                  >
                    {column.label}
                    {active && (dir === "asc" ? " ↑" : " ↓")}
                  </Link>
                </Th>
              );
            })}
          </Tr>
        </THead>
        <TBody>
          {coins.map((coin) => (
            <Tr key={coin.ticker}>
              <Td className="text-xl">{coin.emoji}</Td>
              <Td className="font-medium">
                <Link
                  to={href("/coins/:ticker", { ticker: coin.ticker })}
                  className="hover:underline"
                >
                  {coin.name}
                </Link>
              </Td>
              <Td>
                <Link
                  to={href("/coins/:ticker", { ticker: coin.ticker })}
                  className="text-muted-foreground hover:underline"
                >
                  {coin.ticker}
                </Link>
              </Td>
              <Td numeric>{coin.price}</Td>
              <Td numeric>{coin.change}</Td>
              <Td>@{coin.creator}</Td>
            </Tr>
          ))}
        </TBody>
      </Table>
      {coins.length === 0 && (
        <p className="mt-6 text-muted-foreground">No Coins are listed yet.</p>
      )}
    </main>
  );
}
