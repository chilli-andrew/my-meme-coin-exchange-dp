import { renderToStaticMarkup } from "react-dom/server";
import { createRoutesStub } from "react-router";
import { expect, test } from "vitest";
import { SiteNav } from "./site-nav";

function renderNav(isAdmin: boolean): string {
  const Stub = createRoutesStub([
    { path: "/", Component: () => <SiteNav isAdmin={isAdmin} /> },
  ]);
  return renderToStaticMarkup(<Stub initialEntries={["/"]} />);
}

test("an Admin sees the Admin link", () => {
  expect(renderNav(true)).toContain('href="/admin"');
});

test("anyone else does not", () => {
  const html = renderNav(false);
  expect(html).toContain('href="/coins/new"');
  expect(html).not.toContain('href="/admin"');
});
