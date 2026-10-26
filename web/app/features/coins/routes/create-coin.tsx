import { useState } from "react";
import { Form, href, redirect, useFetcher, useNavigation } from "react-router";
import { api, expectData, submitted } from "~/core/api/client";
import { Button } from "~/core/components/ui/button";
import { FormField } from "~/core/components/ui/form-field";
import { Input } from "~/core/components/ui/input";
import type { Route } from "./+types/create-coin";
import type { clientLoader as startingPriceLoader } from "./starting-price";

export function meta(_: Route.MetaArgs) {
  return [{ title: "Create Coin · Meme Coin Exchange" }];
}

export async function clientLoader() {
  return expectData(api.GET("/api/coins/new"));
}

export async function clientAction({ request }: Route.ClientActionArgs) {
  const form = await request.formData();
  const result = await submitted(
    api.POST("/api/coins", {
      body: {
        name: fieldOf(form, "name"),
        ticker: fieldOf(form, "ticker"),
        emoji: fieldOf(form, "emoji"),
        totalSupply: fieldOf(form, "totalSupply"),
        startingLiquidity: fieldOf(form, "startingLiquidity"),
      },
    }),
  );
  if (!result.ok) return { errors: result.errors };
  return redirect(href("/coins/:ticker", { ticker: result.data.ticker }));
}

function fieldOf(form: FormData, name: string): string {
  const value = form.get(name);
  return typeof value === "string" ? value : "";
}

export default function CreateCoin({
  loaderData,
  actionData,
}: Route.ComponentProps) {
  const [totalSupply, setTotalSupply] = useState("");
  const [startingLiquidity, setStartingLiquidity] = useState("");
  const preview = useFetcher<typeof startingPriceLoader>();
  const submitting = useNavigation().state === "submitting";
  const errors = actionData?.errors ?? {};

  function previewWith(amounts: {
    totalSupply: string;
    startingLiquidity: string;
  }) {
    void preview.load(
      `${href("/coins/new/starting-price")}?${new URLSearchParams(amounts)}`,
    );
  }

  return (
    <main className="mx-auto max-w-md px-4 py-8">
      <h1 className="text-2xl font-semibold">Create Coin</h1>
      <p className="mt-1 text-sm text-muted-foreground">
        80% of the supply goes into the Reserve with your Starting liquidity,
        and you get the other 20%. You have {loaderData.rand}.
      </p>

      <Form method="post" className="mt-6 flex flex-col gap-4">
        <FormField id="name" label="Name" error={errors.name}>
          {(control) => <Input {...control} name="name" required />}
        </FormField>
        <FormField
          id="ticker"
          label="Ticker"
          hint="3 to 6 uppercase letters"
          error={errors.ticker}
        >
          {(control) => (
            <Input
              {...control}
              name="ticker"
              autoCapitalize="characters"
              required
            />
          )}
        </FormField>
        <FormField id="emoji" label="Emoji" error={errors.emoji}>
          {(control) => <Input {...control} name="emoji" required />}
        </FormField>
        <FormField
          id="totalSupply"
          label="Total supply"
          hint="From 100 to 1,000,000,000 Coins"
          error={errors.totalSupply}
        >
          {(control) => (
            <Input
              {...control}
              name="totalSupply"
              inputMode="numeric"
              required
              value={totalSupply}
              onChange={(event) => {
                setTotalSupply(event.currentTarget.value);
                previewWith({
                  totalSupply: event.currentTarget.value,
                  startingLiquidity,
                });
              }}
            />
          )}
        </FormField>
        <FormField
          id="startingLiquidity"
          label="Starting liquidity (Rand)"
          hint="At least R100.00"
          error={errors.startingLiquidity}
        >
          {(control) => (
            <Input
              {...control}
              name="startingLiquidity"
              inputMode="decimal"
              required
              value={startingLiquidity}
              onChange={(event) => {
                setStartingLiquidity(event.currentTarget.value);
                previewWith({
                  totalSupply,
                  startingLiquidity: event.currentTarget.value,
                });
              }}
            />
          )}
        </FormField>

        <p className="text-sm" aria-live="polite">
          Starting Price:{" "}
          <span className="font-medium">{preview.data?.price ?? "—"}</span>
        </p>

        <Button type="submit" disabled={submitting}>
          Create Coin
        </Button>
      </Form>
    </main>
  );
}
