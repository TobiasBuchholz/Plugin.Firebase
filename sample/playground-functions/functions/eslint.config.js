// Lint rules for the sample Cloud Functions. They carry over the TSLint rules this file replaces.
// TSLint's deprecation rule throws with current TypeScript versions, so deprecated APIs went unreported.
const tseslint = require("typescript-eslint");

module.exports = tseslint.config({
  files: ["src/**/*.ts"],
  languageOptions: {
    parser: tseslint.parser,
    parserOptions: {
      project: "./tsconfig.json",
      tsconfigRootDir: __dirname,
    },
  },
  plugins: {
    "@typescript-eslint": tseslint.plugin,
  },
  rules: {
    // -- Errors: constructs that are usually bugs --
    "@typescript-eslint/adjacent-overload-signatures": "error",
    "no-sequences": "error",
    "@typescript-eslint/no-namespace": "error",
    "no-param-reassign": "error",
    "@typescript-eslint/triple-slash-reference": "error",
    "@typescript-eslint/no-unnecessary-type-assertion": "error",
    "no-labels": ["error", { allowLoop: true, allowSwitch: true }],
    "no-cond-assign": "error",
    "no-new-wrappers": "error",
    "constructor-super": "error",
    "no-duplicate-case": "error",
    "@typescript-eslint/no-redeclare": "error",
    "@typescript-eslint/no-shadow": "error",
    "no-empty": ["error", { allowEmptyCatch: true }],
    "@typescript-eslint/no-floating-promises": "error",
    "@typescript-eslint/no-invalid-this": "error",
    "@typescript-eslint/only-throw-error": "error",
    "no-unsafe-finally": "error",
    "@typescript-eslint/no-confusing-void-expression": ["error", { ignoreArrowShorthand: true }],
    "no-duplicate-imports": "error",

    // -- Warnings: constructs worth a second look --
    "@typescript-eslint/no-empty-object-type": "warn",
    "no-var": "warn",
    "eqeqeq": "warn",
    "@typescript-eslint/no-deprecated": "warn",
    "@typescript-eslint/prefer-for-of": "warn",
    "@typescript-eslint/unified-signatures": "warn",
    "prefer-const": "warn",
  },
});
