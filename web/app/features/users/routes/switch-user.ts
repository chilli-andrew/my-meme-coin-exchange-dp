import { redirect } from "react-router";
import { api, expectData } from "~/core/api/client";
import type { Route } from "./+types/switch-user";

export async function clientAction({ request }: Route.ClientActionArgs) {
  const form = await request.formData();
  const handle = form.get("handle");
  // An unknown handle is the API's 404, thrown so the not-found page shows.
  await expectData(
    api.PUT("/api/users/current", {
      body: { handle: typeof handle === "string" ? handle : "" },
    }),
  );

  return redirect(safeRedirectPath(form.get("redirectTo")));
}

function safeRedirectPath(redirectTo: FormDataEntryValue | null): string {
  if (
    typeof redirectTo !== "string" ||
    !redirectTo.startsWith("/") ||
    redirectTo.startsWith("//") ||
    redirectTo.startsWith("/\\")
  ) {
    return "/";
  }
  return redirectTo;
}
