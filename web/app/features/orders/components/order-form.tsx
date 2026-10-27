import { useState } from "react";
import { Form, href, useFetcher, useNavigation } from "react-router";
import type { FieldErrors, Schemas } from "~/core/api/client";
import { Button } from "~/core/components/ui/button";
import { FormField } from "~/core/components/ui/form-field";
import { Input } from "~/core/components/ui/input";
import type { clientLoader as quoteLoader } from "../routes/quote";

/** The side an Order form posts, as the API reads it. */
export type Side = "buy" | "sell";

type Quote = Schemas["FillView"];

const ORDER_FORM_TEXT = {
  buy: {
    amountLabel: () => "Rand to spend",
    youGet: (quote: Quote, ticker: string) => `${quote.coins} ${ticker}`,
    submit: "Buy",
  },
  sell: {
    amountLabel: (ticker: string) => `${ticker} to sell`,
    youGet: (quote: Quote) => quote.rand,
    submit: "Sell",
  },
} as const;

/**
 * One side of the Order panel: an amount, a live Quote for it, and the
 * rejection the last submission came back with.
 */
export function OrderForm({
  side,
  ticker,
  rand,
  holding,
  result,
  delistedError,
}: {
  side: Side;
  ticker: string;
  rand: string;
  holding: string;
  /** The last submission's field errors, or undefined before there is one. */
  result: FieldErrors | undefined;
  /** Why the Coin can't be Bought or Sold, or null while it is listed. */
  delistedError: string | null;
}) {
  const [amount, setAmount] = useState("");
  // Only the open tab is mounted, so a result belongs to this form's Order.
  const [shownResult, setShownResult] = useState(result);
  const [orderError, setOrderError] = useState<string | null>(null);
  const quote = useFetcher<typeof quoteLoader>();
  const submitting = useNavigation().state === "submitting";
  const delisted = delistedError !== null;

  // A new result from the action: show its rejection, or clear the form.
  if (result !== shownResult) {
    setShownResult(result);
    const rejection = result?.amount?.[0] ?? null;
    setOrderError(rejection);
    if (result !== undefined && rejection === null) setAmount("");
  }

  function changeAmount(value: string) {
    setAmount(value);
    setOrderError(null);
    if (value.trim() === "") return;
    const query = new URLSearchParams({ side, amount: value });
    void quote.load(
      `${href("/coins/:ticker/quote", { ticker })}?${query.toString()}`,
    );
  }

  const quoted = amount.trim() === "" ? undefined : quote.data;
  const quoteError = quoted?.ok === false ? firstError(quoted.errors) : null;
  const text = ORDER_FORM_TEXT[side];
  const amountId = `${side}-amount`;
  const quoteId = `${side}-quote`;

  return (
    <Form method="post" className="flex flex-col gap-4">
      <input type="hidden" name="side" value={side} />
      <dl className="grid grid-cols-2 gap-2 text-sm">
        <dt className="text-muted-foreground">Your Rand</dt>
        <dd className="text-right tabular-nums">{rand}</dd>
        <dt className="text-muted-foreground">Your {ticker}</dt>
        <dd className="text-right tabular-nums">{holding}</dd>
      </dl>
      <FormField
        id={amountId}
        label={text.amountLabel(ticker)}
        invalid={orderError !== null || quoteError !== null}
        describedBy={quoteId}
      >
        {(control) => (
          <Input
            {...control}
            name="amount"
            inputMode="decimal"
            autoComplete="off"
            required
            disabled={delisted}
            value={amount}
            onChange={(event) => changeAmount(event.currentTarget.value)}
          />
        )}
      </FormField>
      <p id={quoteId} className="text-sm" aria-live="polite">
        {delisted ? (
          <span className="text-muted-foreground">{delistedError}.</span>
        ) : orderError !== null ? (
          <span className="text-destructive">{orderError}</span>
        ) : quoted === undefined ? (
          <span className="text-muted-foreground">
            Enter an amount to see a quote.
          </span>
        ) : quoted.ok ? (
          <>
            You get{" "}
            <span className="font-medium">
              {text.youGet(quoted.data, ticker)}
            </span>
            , and the Price moves to{" "}
            <span className="font-medium">{quoted.data.price}</span>.
          </>
        ) : (
          <span className="text-destructive">{quoteError}</span>
        )}
      </p>
      <Button type="submit" disabled={submitting || delisted}>
        {text.submit} {ticker}
      </Button>
    </Form>
  );
}

/** The amount's rejection, or the side's if the amount had none. */
function firstError(errors: FieldErrors): string | null {
  return errors.amount?.[0] ?? errors.side?.[0] ?? null;
}
