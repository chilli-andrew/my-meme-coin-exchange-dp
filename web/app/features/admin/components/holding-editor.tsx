import { Form, useSubmit } from "react-router";
import type { Schemas } from "~/core/api/client";
import { Button } from "~/core/components/ui/button";
import { FormField } from "~/core/components/ui/form-field";
import { Input } from "~/core/components/ui/input";
import { Label } from "~/core/components/ui/label";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "~/core/components/ui/select";

/**
 * Sets one User's Holding of one Coin (or Rand) to an exact amount. The
 * pickers reload the page, so the amount shown always comes from the API.
 */
export function HoldingEditor({
  editor,
  error,
}: {
  editor: Schemas["HoldingEditorView"];
  error?: string;
}) {
  const submit = useSubmit();
  const pick = (pickers: { user: string; holding: string }) => {
    void submit(pickers, { method: "get" });
  };

  return (
    <>
      <h2 className="mt-10 text-lg font-semibold">Holdings</h2>
      <p className="mt-1 text-sm text-muted-foreground">
        Rand goes to the cent and a Coin to a millionth. The edit replaces the
        Holding and nothing else.
      </p>

      <div className="mt-4 flex flex-wrap items-end gap-3">
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="user">User</Label>
          <Select
            value={editor.user}
            onValueChange={(user) => pick({ user, holding: editor.holding })}
          >
            <SelectTrigger id="user" className="min-w-40">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {editor.users.map((handle) => (
                <SelectItem key={handle} value={handle}>
                  {`@${handle}`}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        <div className="flex flex-col gap-1.5">
          <Label htmlFor="holding">Coin or Rand</Label>
          <Select
            value={editor.holding}
            onValueChange={(holding) => pick({ user: editor.user, holding })}
          >
            <SelectTrigger id="holding" className="min-w-40">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {editor.holdings.map((option) => (
                <SelectItem key={option.value} value={option.value}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        <Form
          method="post"
          // Posts to the pickers' own URL, so a refused amount comes back to
          // the Holding it was typed for rather than to the Admin's Rand.
          action={`?${new URLSearchParams({
            user: editor.user,
            holding: editor.holding,
          }).toString()}`}
          className="flex items-end gap-2"
        >
          <input type="hidden" name="intent" value="set-holding" />
          <input type="hidden" name="user" value={editor.user} />
          <input type="hidden" name="holding" value={editor.holding} />
          <FormField
            id="amount"
            label="Amount"
            // The error shows below the whole row, not under the field.
            invalid={error !== undefined}
            describedBy={error === undefined ? undefined : "amount-error"}
          >
            {(control) => (
              <Input
                {...control}
                // Keyed so picking another Holding shows its amount.
                key={`${editor.user}-${editor.holding}-${editor.amount}`}
                name="amount"
                inputMode="decimal"
                className="w-40"
                defaultValue={editor.amount}
              />
            )}
          </FormField>
          <Button type="submit">Save</Button>
        </Form>
      </div>
      {error !== undefined && (
        <p id="amount-error" className="mt-2 text-sm text-destructive">
          {error}
        </p>
      )}
    </>
  );
}
