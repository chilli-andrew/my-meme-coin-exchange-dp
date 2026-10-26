import type { FieldErrors } from "~/core/api/client";
import {
  Tabs,
  TabsContent,
  TabsList,
  TabsTrigger,
} from "~/core/components/ui/tabs";
import { OrderForm, type Side } from "./order-form";

const SIDES: readonly Side[] = ["buy", "sell"];

/**
 * Buying and Selling a Coin, as two tabs over one form each, so a Coin's page
 * renders a single element for the whole of placing an Order.
 */
export function OrderPanel({
  ticker,
  rand,
  holding,
  result,
  delistedError,
}: {
  ticker: string;
  rand: string;
  holding: string;
  /** The last submission's field errors, or undefined before there is one. */
  result: FieldErrors | undefined;
  /** Why the Coin can't be Bought or Sold, or null while it is listed. */
  delistedError: string | null;
}) {
  return (
    <Tabs defaultValue="buy">
      <TabsList>
        <TabsTrigger value="buy">Buy</TabsTrigger>
        <TabsTrigger value="sell">Sell</TabsTrigger>
      </TabsList>
      {SIDES.map((side) => (
        <TabsContent key={side} value={side}>
          <OrderForm
            side={side}
            ticker={ticker}
            rand={rand}
            holding={holding}
            result={result}
            delistedError={delistedError}
          />
        </TabsContent>
      ))}
    </Tabs>
  );
}
