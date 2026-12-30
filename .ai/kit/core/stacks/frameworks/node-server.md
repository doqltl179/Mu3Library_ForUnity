---
id: node-server
title: Node.js Server Frameworks
kind: framework
applies_to: []
related: [typescript, sql, docker]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://nodejs.org/docs/latest/api/", "https://expressjs.com/en/guide/migrating-5/", "https://fastify.dev/docs/latest/", "https://docs.nestjs.com/", "https://docs.nestjs.com/migration-guide", "https://hono.dev/docs", "https://github.com/honojs/hono/blob/main/docs/MIGRATION.md", "https://docs.aws.amazon.com/lambda/latest/dg/lambda-nodejs.html"]
---

# Node.js Server Frameworks

## Conventions
- Route every error to one handler: Express error middleware (four arguments), Fastify `setErrorHandler`, Nest exception filters, or Hono `app.onError`. Map domain errors to status codes there.
- Load configuration from environment variables once at startup into a validated, typed object; exit with a clear message when a required value is missing. Elsewhere read that object, not `process.env`.
- Log structured entries through the project logger with a request id; never log secrets, tokens, or raw bodies containing personal data.
- Create database pools and HTTP clients once per process and reuse them; set timeouts on outbound calls and a size limit on request bodies.
- Shut down gracefully on `SIGTERM` and `SIGINT`: stop accepting connections (`server.close()`, `fastify.close()`, Nest `app.enableShutdownHooks()`), finish in-flight requests, close pools, then exit, under a hard timeout.
- Nest: inject dependencies through constructors; validate DTOs with a global `ValidationPipe` using `whitelist: true`.
- Fastify: register routes as plugins and declare request and response JSON schemas; response schemas also drop unlisted fields.

## Verify
- `commands.run`, then call the health endpoint and one changed route.

## Pitfalls
- Behind a reverse proxy, `req.ip` and protocol report the proxy unless trusted proxies are configured; set the framework's trust-proxy option to the real topology.

## Version Notes
- Express 4 ignores rejected promises from `async` handlers, so the request hangs; wrap the handler or call `next(err)`. Express 5 is the current major: rejected promises from handlers reach error middleware, and route path syntax changed (wildcards must be named, for example `/*splat`) (as of 2026-12, per the expressjs.com migration guide).
- Fastify 5 requires Node.js 20 or later; NestJS 11 uses Express 5 by default; NestJS 12 ships its core packages as ESM and needs Node.js 20.19+ or 22.12+ (as of 2026-12, per fastify.dev and docs.nestjs.com).
- Hono 5 is published as ESM only. On Node.js it needs 22.12+, where `require("hono")` still works. TypeScript needs `moduleResolution` `bundler`, `node16`, or `nodenext`, and `module` `nodenext` when it compiles to CommonJS. The runtime adapters moved from `hono/<runtime>` to `@hono/<runtime>` packages, and signed cookies that Hono 4 issued fail verification (as of 2026-12, per the Hono migration guide).
- AWS Lambda turns `require()` of ES modules off by default on its Node.js 20, 22, and 24 runtimes, so a CommonJS app that loads NestJS 12 or Hono 5 with `require()` at run time fails there. Run the app as ESM, or set `NODE_OPTIONS=--experimental-require-module`, which ends the function's SLA and AWS Support eligibility (as of 2026-12, per docs.aws.amazon.com and docs.nestjs.com).
- Node.js 20.6+ loads `.env` files with `--env-file` without extra packages (as of 2026-12, per nodejs.org).
