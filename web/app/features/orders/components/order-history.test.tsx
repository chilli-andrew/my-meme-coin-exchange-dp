import { renderToStaticMarkup } from "react-dom/server";
import { MemoryRouter } from "react-router";
import { describe, expect, test } from "vitest";
import type { Schemas } from "~/core/api/client";
import { OrderHistory } from "./order-history";

type OrderHistoryRow = Schemas["OrderHistoryRowView"];

/**
 * The Order history rendered to markup. No DOM: it takes a prop and returns
 * elements, so a string is the whole of what there is to assert on.
 */
function render(rows: OrderHistoryRow[], identityLabel = "User") {
  return renderToStaticMarkup(
    <MemoryRouter>
      <OrderHistory history={{ identityLabel, rows }} />
    </MemoryRouter>,
  );
}

function row(overrides: Partial<OrderHistoryRow> = {}): OrderHistoryRow {
  return {
    id: 1,
    time: "14 Mar 2026, 14:00",
    identity: { kind: "user", handle: "bob" },
    side: "Buy",
    rand: "R100.00",
    coins: "38.095238",
    price: "R2.76",
    ...overrides,
  };
}

describe("the Order history", () => {
  test("shows every column of a row as it was handed them", () => {
    const markup = render([row()]);

    for (const cell of [
      "14 Mar 2026, 14:00",
      "Buy",
      "R100.00",
      "38.095238",
      "R2.76",
    ]) {
      expect(markup).toContain(cell);
    }
  });

  test("heads the column that moves with the scope as the history names it", () => {
    expect(render([row()], "User")).toContain("<th");
    expect(render([row()], "User")).toContain(">User</th>");
    expect(render([row()], "Coin")).toContain(">Coin</th>");
  });

  test("names the User who placed the Order on a Coin's Order history", () => {
    expect(render([row()])).toContain("@bob");
  });

  test("links to the Coin an Order was placed in on a User's Order history", () => {
    const markup = render(
      [row({ identity: { kind: "coin", emoji: "🐸", ticker: "FROG" } })],
      "Coin",
    );

    expect(markup).toContain('href="/coins/FROG"');
    expect(markup).toContain("FROG");
  });

  test("renders the rows in the order it was handed them", () => {
    const markup = render([
      row({ id: 1, price: "R3.00" }),
      row({ id: 2, price: "R2.00" }),
    ]);

    expect(markup.indexOf("R3.00")).toBeLessThan(markup.indexOf("R2.00"));
  });

  test("renders a head and no rows for an empty Order history", () => {
    const markup = render([]);

    expect(markup).toContain(">Time</th>");
    expect(markup).toContain("<tbody");
    expect(markup).not.toContain("<td");
  });
});
