import { defineConfig } from "vitest/config";

export default defineConfig({
  test: {
    include: ["**/*.test.ts"],
    // Every test builds real git repositories, which takes a moment on Windows.
    testTimeout: 20_000,
  },
});
