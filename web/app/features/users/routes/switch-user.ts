import { data, redirect } from "react-router";
import { api } from "~/core/api/client";
import type { Route } from "./+types/switch-user";

export async function clientAction({ request }: Route.ClientActionArgs) {
  const form = await request.formData();
  const handle = form.get("handle");
  const { error } = await api.PUT("/api/users/current", {
    body: { handle: typeof handle === "string" ? handle : "" },
  });
  if (error !== undefined) {
    throw data("Unknown User", { status: 400 });
  }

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
