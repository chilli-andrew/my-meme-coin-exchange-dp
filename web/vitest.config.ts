import { defineConfig } from "vitest/config";

export default defineConfig({
  resolve: {
    tsconfigPaths: true,
  },
  test: {
    // `.tsx` as well as `.ts`: a component test is a `.test.tsx`, and a glob
    // that names only `.ts` drops one silently rather than failing.
    include: ["app/**/*.test.{ts,tsx}"],
  },
});
