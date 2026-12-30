---
id: docker
title: Docker
kind: infra
applies_to: ["**/Dockerfile*", "**/*.dockerfile", "**/.dockerignore", "**/compose*.y*ml", "**/docker-compose*.y*ml", "**/docker-bake.hcl"]
related: [kubernetes, github-actions, shell]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://docs.docker.com/build/building/best-practices/", "https://docs.docker.com/reference/dockerfile/", "https://docs.docker.com/build/building/secrets/", "https://docs.docker.com/build/checks/", "https://docs.docker.com/reference/compose-file/", "https://docs.docker.com/reference/compose-file/version-and-name/", "https://docs.docker.com/compose/intro/history/", "https://docs.docker.com/engine/release-notes/23.0/"]
---

# Docker

## Detect
- Base image update tooling (for example Dependabot or Renovate) and the pin format it expects.

## Conventions
- Pin base images to an exact version tag, plus `@sha256:<digest>` when builds must be reproducible; never `latest`.
- Speed up package installs with BuildKit cache mounts (`RUN --mount=type=cache,target=<cache-dir> ...`).
- Pass build-time secrets with `RUN --mount=type=secret,id=<id>` and `docker build --secret id=<id>,src=<file>`; never through `ARG`, `ENV`, or `COPY`, which persist in image layers or metadata.
- Run as non-root: create a user, `COPY --chown`, and set `USER <uid>`; a numeric UID lets orchestrators verify non-root.
- Define `HEALTHCHECK` (or compose `healthcheck`) and gate dependents with `depends_on: {<svc>: {condition: service_healthy}}`.
- Prefer `COPY` over `ADD`, except to extract a local tar archive or fetch a remote file with a checksum.

## Verify
- Lint: `docker build --check .` (build checks without building), and `hadolint <Dockerfile>` when installed.
- Confirm the runtime user with `docker inspect --format '{{.Config.User}}' <image>`.
- Scan when a scanner is available: `docker scout cves <image>` or `trivy image <image>`.

## Version Notes
- Compose's top-level `version:` element is obsolete; omit it (as of 2026-12, per Compose file reference).
- Use `docker compose`: Compose v2 and v5 are the supported versions, and v5 continues v2 with the same commands and files (there is no v3 or v4 of the tool). Standalone `docker-compose` V1 is end of life (as of 2026-12, per the Compose history page).
- BuildKit is the default builder on Linux from Docker Engine 23.0 (as of 2026-12, per Docker Engine release notes).
- Build checks (`docker build --check`) need Buildx 0.15.0 or later and Dockerfile frontend 1.8 or later (as of 2026-12, per Docker build checks docs).
