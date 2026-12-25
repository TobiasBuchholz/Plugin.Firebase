// Lint rules for the sample Cloud Functions. They carry over the TSLint rules this file replaces.
// TSLint's deprecation rule throws with current TypeScript versions, so deprecated APIs went unreported.
const { builtinModules } = require("node:module");
const tseslint = require("typescript-eslint");
const { dependencies = {} } = require("./package.json");

// Stands in for TSLint's no-implicit-dependencies. Only the packages under "dependencies" are installed when
// the functions are deployed, so an import of anything else, such as a package that is only there because
// another one depends on it, builds locally and then fails to load.
const noImplicitDependencies = {
  meta: {
    type: "problem",
    schema: [],
    messages: {
      undeclared: "Module '{{name}}' is not listed under dependencies in package.json.",
    },
  },
  create(context) {
    // A template literal without placeholders, as in require(`name`), names a module just like a string does.
    function specifierOf(source) {
      if (!source) {
        return undefined;
      }
      if (source.type === "TemplateLiteral") {
        return source.expressions.length === 0 ? source.quasis[0].value.cooked : undefined;
      }
      return source.value;
    }

    function check(source) {
      const specifier = specifierOf(source);
      if (typeof specifier !== "string") {
        return;
      }
      if (specifier.startsWith(".") || specifier.startsWith("/")) {
        return;
      }
      if (specifier.startsWith("node:") || builtinModules.includes(specifier)) {
        return;
      }
      const parts = specifier.split("/");
      const name = specifier.startsWith("@") ? parts.slice(0, 2).join("/") : parts[0];
      if (!Object.hasOwn(dependencies, name)) {
        context.report({ node: source, messageId: "undeclared", data: { name } });
      }
    }

    return {
      ImportDeclaration: (node) => check(node.source),
      ExportNamedDeclaration: (node) => check(node.source),
      ExportAllDeclaration: (node) => check(node.source),
      ImportExpression: (node) => check(node.source),
      TSExternalModuleReference: (node) => check(node.expression),
      CallExpression(node) {
        if (node.callee.type === "Identifier" && node.callee.name === "require" && node.arguments.length === 1) {
          check(node.arguments[0]);
        }
      },
    };
  },
};

module.exports = tseslint.config(
  // tsc writes the compiled JavaScript to lib and keeps eslint-disable comments in it. The rules below aren't
  // registered for those files, so linting them would fail on such a comment.
  { ignores: ["lib/"] },
  {
    // Every TypeScript source that tsconfig.json compiles, .cts and .mts included.
    files: ["src/**/*.{ts,tsx,cts,mts}"],
    languageOptions: {
      parser: tseslint.parser,
      parserOptions: {
        project: "./tsconfig.json",
        tsconfigRootDir: __dirname,
      },
    },
    plugins: {
      "@typescript-eslint": tseslint.plugin,
      local: { rules: { "no-implicit-dependencies": noImplicitDependencies } },
    },
    rules: {
      // -- Errors: constructs that are usually bugs --
      "@typescript-eslint/adjacent-overload-signatures": "error",
      "no-sequences": ["error", { allowInParentheses: false }],
      "@typescript-eslint/no-namespace": "error",
      "no-param-reassign": "error",
      "@typescript-eslint/triple-slash-reference": "error",
      "@typescript-eslint/no-unnecessary-type-assertion": "error",
      "no-labels": ["error", { allowLoop: true, allowSwitch: true }],
      "no-cond-assign": ["error", "always"],
      "no-new-wrappers": "error",
      "constructor-super": "error",
      "no-duplicate-case": "error",
      "@typescript-eslint/no-redeclare": "error",
      "@typescript-eslint/no-shadow": "error",
      "no-empty": ["error", { allowEmptyCatch: true }],
      "@typescript-eslint/no-empty-function": [
        "error",
        { allow: ["private-constructors", "protected-constructors"] },
      ],
      "@typescript-eslint/no-floating-promises": "error",
      "@typescript-eslint/no-invalid-this": "error",
      "@typescript-eslint/only-throw-error": "error",
      "no-unsafe-finally": "error",
      "@typescript-eslint/no-confusing-void-expression": ["error", { ignoreArrowShorthand: true }],
      "no-duplicate-imports": "error",
      "local/no-implicit-dependencies": "error",

      // -- Warnings: constructs worth a second look --
      "@typescript-eslint/no-empty-object-type": "warn",
      "no-var": "warn",
      "eqeqeq": "warn",
      "@typescript-eslint/no-deprecated": "warn",
      "@typescript-eslint/prefer-for-of": "warn",
      "@typescript-eslint/unified-signatures": "warn",
      "prefer-const": "warn",
    },
  },
);
