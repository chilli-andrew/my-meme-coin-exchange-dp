import js from "@eslint/js";
import reactHooks from "eslint-plugin-react-hooks";
import { defineConfig, globalIgnores } from "eslint/config";
import globals from "globals";
import tseslint from "typescript-eslint";

const reachPastBarrel = {
  group: ["~/features/*/components/*", "~/features/*/routes/*"],
  message: "Import from the feature's index.ts instead.",
};
const routerDom = {
  group: ["react-router-dom"],
  message: "Removed in React Router v8. Use 'react-router' or 'react-router/dom'.",
};
// From a feature root, every `../` leaves the feature; from one directory deeper, every `../../` does.
const leaveFeature = (up) => ({
  group: [`${up}*`, `${up}**`],
  message:
    "Relative imports stay inside the feature. Reach another feature through ~/features/<name>.",
});
const structural = (...extra) => ({
  "no-restricted-imports": ["error", { patterns: [reachPastBarrel, routerDom, ...extra] }],
});

export default defineConfig([
  globalIgnores(["build/", ".react-router/", "node_modules/", "app/core/api/schema.d.ts"]),
  js.configs.recommended,
  tseslint.configs.recommendedTypeChecked,
  reactHooks.configs.flat["recommended-latest"],
  {
    languageOptions: {
      globals: { ...globals.browser, ...globals.node },
      parserOptions: {
        projectService: true,
        tsconfigRootDir: import.meta.dirname,
      },
    },
    rules: {
      // React Router loaders and actions throw `data()` and `Response`s.
      "@typescript-eslint/only-throw-error": [
        "error",
        {
          allow: [
            { from: "lib", name: "Response" },
            {
              from: "package",
              package: "react-router",
              name: "DataWithResponseInit",
            },
          ],
        },
      ],
      "@typescript-eslint/no-unused-vars": [
        "error",
        { argsIgnorePattern: "^_", varsIgnorePattern: "^_" },
      ],
    },
  },
  {
    files: ["**/*.js"],
    extends: [tseslint.configs.disableTypeChecked],
  },
  { files: ["app/features/*/*.{ts,tsx}"], rules: structural(leaveFeature("../")) },
  { files: ["app/features/*/*/*.{ts,tsx}"], rules: structural(leaveFeature("../../")) },
  { files: ["app/*.{ts,tsx}"], rules: structural() },
  {
    files: ["app/core/**/*.{ts,tsx}"],
    rules: {
      "no-restricted-imports": [
        "error",
        {
          patterns: [
            routerDom,
            {
              group: ["~/features/*", "~/features/*/**", "**/features/**"],
              message: "core/ never imports from features/.",
            },
          ],
        },
      ],
    },
  },
]);
