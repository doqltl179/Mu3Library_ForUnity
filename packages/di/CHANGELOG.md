# Changelog — Mu3 Library DI

Release history for `com.github.doqltl179.mu3library.di`.

Detailed per-release notes live in the repository root `CHANGELOG.md` under the `di/x.y.z` tags; this file marks the package-local view of them.

## [Unreleased]

## [0.2.1] - 2026-12-24

- See `di/0.2.1` in the repository root `CHANGELOG.md`. Highlights: a core destroyed while it prepares on the UniTask path leaves `CoreRoot` and disposes its scope.

## [0.2.0] - 2026-11-22

- See `di/0.2.0` in the repository root `CHANGELOG.md`. Highlights: `CoreBase` adds `RegisterClass<TService, TImpl>`, `RegisterInstance`, and `RegisterFactory`, so a core registers an implementation of its choice, an object set up outside the container, or a factory, with a lifetime and a key.

## [0.1.0] - 2026-11-20

- See `di/0.1.0` in the repository root `CHANGELOG.md`. First release: the DI container with `CoreBase` and `CoreRoot`, its link.xml processor, and the DI Validator and Runtime Diagnostics drawers, which came with Base up to Base 0.28.0, in a package of its own.
