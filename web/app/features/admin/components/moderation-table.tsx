import { Form, href, Link } from "react-router";
import type { Schemas } from "~/core/api/client";
import { Badge } from "~/core/components/ui/badge";
import { Button } from "~/core/components/ui/button";
import { Table, TBody, Td, Th, THead, Tr } from "~/core/components/ui/table";

/**
 * Every Coin, oldest first, with whether it is listed, and a button that
 * Delists a listed Coin or Relists a delisted one.
 */
export function ModerationTable({
  coins,
}: {
  coins: Schemas["ModeratedCoinView"][];
}) {
  return (
    <>
      <h2 className="mt-8 text-lg font-semibold">Coins</h2>
      <Table className="mt-2">
        <THead>
          <Tr>
            <Th>
              <span className="sr-only">Emoji</span>
            </Th>
            <Th>Coin</Th>
            <Th>Status</Th>
            {/* `pr-0` where the hand-rolled cell simply omitted `pr-4`. */}
            <Th className="pr-0">
              <span className="sr-only">Actions</span>
            </Th>
          </Tr>
        </THead>
        <TBody>
          {coins.map((coin) => (
            <Tr key={coin.ticker}>
              <Td className="text-xl">{coin.emoji}</Td>
              <Td>
                <Link
                  to={href("/coins/:ticker", { ticker: coin.ticker })}
                  className="font-medium hover:underline"
                >
                  {coin.name}
                </Link>{" "}
                <span className="text-muted-foreground">{coin.ticker}</span>
              </Td>
              <Td>
                <Badge variant={coin.isDelisted ? "destructive" : "secondary"}>
                  {coin.status}
                </Badge>
              </Td>
              {/* Not `numeric`: right-aligned buttons, not a column of figures. */}
              <Td className="pr-0 text-right">
                <Form method="post">
                  <input type="hidden" name="ticker" value={coin.ticker} />
                  <input
                    type="hidden"
                    name="intent"
                    value={coin.isDelisted ? "relist" : "delist"}
                  />
                  <Button type="submit" variant="outline" size="sm">
                    {coin.isDelisted ? "Relist" : "Delist"}
                  </Button>
                </Form>
              </Td>
            </Tr>
          ))}
        </TBody>
      </Table>
      {coins.length === 0 && (
        <p className="mt-6 text-muted-foreground">
          Nobody has created a Coin yet.
        </p>
      )}
    </>
  );
}
