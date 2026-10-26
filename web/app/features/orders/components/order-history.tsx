import { href, Link } from "react-router";
import type { Schemas } from "~/core/api/client";
import {
  Table,
  TBody,
  Td,
  Th,
  THead,
  Tr,
} from "~/core/components/ui/table";

/**
 * The Order history as a table, in the display strings the API sends. Callers
 * supply the heading and the empty state, which differ between pages; the
 * scoped column's heading arrives in `history`.
 */
export function OrderHistory({
  history,
}: {
  history: Schemas["OrderHistoryView"];
}) {
  const { identityLabel, rows } = history;

  return (
    <Table>
      <THead>
        <Tr>
          <Th>Time</Th>
          <Th>{identityLabel}</Th>
          <Th>Side</Th>
          <Th numeric>Rand</Th>
          <Th numeric>Coins</Th>
          <Th numeric>Price</Th>
        </Tr>
      </THead>
      <TBody>
        {rows.map((row) => (
          <Tr key={row.id}>
            <Td className="whitespace-nowrap">{row.time}</Td>
            <Td>
              <Identity identity={row.identity} />
            </Td>
            <Td>{row.side}</Td>
            <Td numeric>{row.rand}</Td>
            <Td numeric>{row.coins}</Td>
            <Td numeric>{row.price}</Td>
          </Tr>
        ))}
      </TBody>
    </Table>
  );
}

/** Who the Order was with: the User who placed it, or the Coin it was in. */
function Identity({
  identity,
}: {
  identity: Schemas["OrderHistoryIdentity"];
}) {
  if ("handle" in identity) return <>@{identity.handle}</>;
  return (
    <Link
      to={href("/coins/:ticker", { ticker: identity.ticker })}
      className="hover:underline"
    >
      <span aria-hidden>{identity.emoji}</span> {identity.ticker}
    </Link>
  );
}
