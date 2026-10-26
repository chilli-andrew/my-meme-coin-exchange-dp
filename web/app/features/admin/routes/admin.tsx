import { api, expectData, submitted } from "~/core/api/client";
import { HoldingEditor } from "../components/holding-editor";
import { ModerationTable } from "../components/moderation-table";
import type { Route } from "./+types/admin";

export function meta(_: Route.MetaArgs) {
  return [{ title: "Admin · Meme Coin Exchange" }];
}

/**
 * Every Coin, listed and delisted, oldest first, plus the Holding the
 * editor's pickers (`?user=&holding=`) are on. A non-Admin gets a 403.
 */
export async function clientLoader({ request }: Route.ClientLoaderArgs) {
  const pickers = new URL(request.url).searchParams;
  return expectData(
    api.GET("/api/admin", {
      params: {
        query: {
          user: pickers.get("user") ?? undefined,
          holding: pickers.get("holding") ?? undefined,
        },
      },
    }),
  );
}

/**
 * The page's forms post here, each naming its `intent`; each intent calls
 * its own Admin endpoint. A refused amount comes back as field errors; after
 * a Delist or Relist the page reloads to show the Coin's new status.
 */
export async function clientAction({ request }: Route.ClientActionArgs) {
  const form = await request.formData();
  switch (fieldOf(form, "intent")) {
    case "set-holding": {
      const result = await submitted(
        api.PUT("/api/admin/holdings", {
          body: {
            user: fieldOf(form, "user"),
            holding: fieldOf(form, "holding"),
            amount: fieldOf(form, "amount"),
          },
        }),
      );
      return result.ok ? null : { errors: result.errors };
    }
    case "delist":
      await expectData(
        api.POST("/api/admin/coins/{ticker}/delist", {
          params: { path: { ticker: fieldOf(form, "ticker") } },
        }),
      );
      return null;
    case "relist":
      await expectData(
        api.POST("/api/admin/coins/{ticker}/relist", {
          params: { path: { ticker: fieldOf(form, "ticker") } },
        }),
      );
      return null;
    default:
      throw new Response(null, { status: 400, statusText: "Bad Request" });
  }
}

function fieldOf(form: FormData, name: string): string {
  const value = form.get(name);
  return typeof value === "string" ? value : "";
}

export default function Admin({
  loaderData,
  actionData,
}: Route.ComponentProps) {
  const { coins, editor } = loaderData;

  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <h1 className="text-2xl font-semibold">Admin</h1>
      <p className="mt-2 text-sm text-muted-foreground">
        Delisting a Coin takes it off the Exchange and stops every Buy and Sell.
        Relisting puts it back.
      </p>

      <ModerationTable coins={coins} />

      <HoldingEditor editor={editor} error={actionData?.errors.amount?.[0]} />
    </main>
  );
}
