---
id: nextjs
title: Next.js
kind: framework
applies_to: ["**/app/**/*.tsx", "**/app/**/route.ts", "**/pages/**/*.tsx", "**/next.config.*"]
related: [react, typescript, node-server]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://nextjs.org/docs", "https://nextjs.org/blog", "https://nextjs.org/blog/next-15", "https://nextjs.org/blog/next-16", "https://nextjs.org/blog/next-16-4", "https://nextjs.org/docs/app/api-reference/file-conventions/route-segment-config/runtime", "https://nextjs.org/docs/app/api-reference/file-conventions/proxy", "https://nextjs.org/docs/app/guides/upgrading/version-16", "https://nextjs.org/docs/15/app/api-reference/turbopack", "https://nextjs.org/support-policy", "https://nextjs.org/blog/deprecating-webpack-support-as-nextjs-moves-to-turbopack"]
---

# Next.js

## Detect
- `next` version in `package.json` and `next.config.(js|mjs|ts)`; read the config for `output`, `images`, caching options, and experimental flags.
- Per-route runtime: `export const runtime = "edge"` limits which Node.js APIs are available; it is deprecated from Next.js 16.3 («Version Notes»).
- Bundler: on Next.js 16, Turbopack unless the scripts pass `--webpack`; a `webpack` key in the config without a `turbopack` key or a bundler flag makes `next build` fail. On 15 and older, webpack unless the scripts pass `--turbopack` or `--turbo`.

## Conventions
- Keep secrets and server-only modules (database clients, `fs`, private keys) out of client code; add `import "server-only"` to modules that must never reach the client bundle.
- Treat every Server Action and Route Handler as a public endpoint: authenticate, authorize, and validate input inside it.
- Set metadata with `metadata`/`generateMetadata` in the App Router. `next/head`, `getServerSideProps`, `getStaticProps`, and `getStaticPaths` are Pages Router only.

## Verify
- `commands.build` (`next build`) catches server/client boundary, type, and prerender errors; run it after boundary, routing, or config changes.

## Pitfalls
- Reading `cookies()`, `headers()`, or `searchParams` makes a route dynamic; keep them out of layouts meant to be static.

## Version Notes
- Next.js 15: `cookies()`, `headers()`, `draftMode()`, `params`, and `searchParams` are async and must be awaited; `fetch` and `GET` Route Handlers are not cached by default; the App Router requires React 19 (as of 2026-12, per nextjs.org/blog/next-15).
- Next.js 16: Turbopack is the default bundler; `middleware.ts` is renamed `proxy.ts`, which runs on the Node.js runtime (`middleware.ts` is deprecated, kept only for Edge use, and will be removed in a later version); `next lint` is removed in favor of running the linter directly; explicit caching uses the `"use cache"` directive when `cacheComponents` is enabled (as of 2026-12, per nextjs.org/blog/next-16).
- From Next.js 16.3 the Edge Runtime is deprecated: do not add `runtime = "edge"`, and remove the `runtime` export from route files, since Node.js is the default. With `cacheComponents` on, remove `runtime = "nodejs"` too. `proxy.ts` always runs on Node.js and throws when `runtime` is set (as of 2026-12, per the nextjs.org runtime and proxy references and the `v16.3.0` tag of vercel/next.js).
- From Next.js 16.4, `create-next-app` enables `cacheComponents` in new apps; existing apps keep their config value (as of 2026-12, per nextjs.org/blog/next-16-4).
- Next.js 17, planned for early 2027, removes webpack support. Next.js 16 stays in LTS through late 2028; Next.js 15 gets security releases through 2027-01-31 (as of 2026-12, per nextjs.org/support-policy and the nextjs.org webpack deprecation post).
