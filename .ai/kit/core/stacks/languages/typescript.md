---
id: typescript
title: TypeScript / JavaScript
kind: language
applies_to: ["**/*.ts", "**/*.tsx", "**/*.mts", "**/*.cts", "**/*.js", "**/*.jsx", "**/*.mjs", "**/*.cjs"]
related: [react, nextjs, vue, node-server, react-native]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://www.typescriptlang.org/docs/", "https://devblogs.microsoft.com/typescript/", "https://devblogs.microsoft.com/typescript/announcing-typescript-6-0/", "https://devblogs.microsoft.com/typescript/announcing-typescript-7-0/", "https://devblogs.microsoft.com/typescript/announcing-typescript-7-1/", "https://nodejs.org/en/about/previous-releases", "https://nodejs.org/en/blog/announcements/evolving-the-nodejs-release-schedule"]
---

# TypeScript / JavaScript

## Conventions
- Validate external data (HTTP, storage, environment) at the boundary with the project's schema library before trusting its type.

## Pitfalls
- `as` casts and non-null `!` hide real errors; narrow with checks instead.

## Version Notes
- TypeScript 6.0 changes defaults, such as `strict`, which is now on. 7.0 keeps them, ships a native compiler, and turns 6.0 deprecations into errors (for example `moduleResolution: "node"`, `baseUrl`, `target: "es5"`). Check the project's major version before editing `tsconfig` (as of 2026-12, per devblogs.microsoft.com/typescript).
- Tools written for the JS API of TypeScript 6 and earlier do not run on 7.x: 7.0 ships no API, and 7.1 ships a different one under `typescript/sync`, `typescript/async`, `typescript/ast`, and others. Until such a tool supports 7.1, alias the package name it imports: `"typescript": "npm:@typescript/typescript6@^6.0.2"` in `devDependencies`. After that, `tsc` silently runs 6.0 (npm) or is missing (pnpm), and 6.0 is also available as `tsc6`; add `"@typescript/native": "npm:typescript@^7.0.2"` when the project also needs the `tsc` of 7.x (as of 2026-12, per devblogs.microsoft.com/typescript and test installs with npm 10 and pnpm 9).
- Check the project's TypeScript and Node.js versions before using newer syntax or APIs. Through Node.js 26 only even-numbered releases become LTS; from Node.js 27 there is one major release per year and every release becomes LTS (as of 2026-12, per nodejs.org release schedule announcement).
