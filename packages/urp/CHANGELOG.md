# Changelog — Mu3 Library URP

Release history for `com.github.doqltl179.mu3library.urp`.

Detailed per-release notes live in the repository root `CHANGELOG.md` under the `urp/x.y.z` tags; this file marks the package-local view of them.

## [Unreleased]

## [0.6.0] - 2026-12-25

- See `urp/0.6.0` in the repository root `CHANGELOG.md`. Highlights: the package no longer depends on Base; its screen effects at `AfterRenderingPostProcessing` show on every camera of a stack; and a pass of your own can draw the same way with `ScreenPassBase.BlitCameraColor(...)`.

## [0.5.1] - 2026-12-24

- See `urp/0.5.1` in the repository root `CHANGELOG.md`. Highlights: `CameraStackSetter` no longer warns when it adds a camera right after the last one of the stack, such as the first camera of an empty stack.

## [0.5.0] - 2026-11-20

- See `urp/0.5.0` in the repository root `CHANGELOG.md`. Highlights: the package folder moved to `packages/urp`, so its Git URL takes `?path=packages/urp`; the ScreenEffect sample is removed; and the assembly no longer references `Mu3Library.DI`, so URP compiles without the DI package.

## [0.4.0] - 2026-10-31

- See `urp/0.4.0` in the repository root `CHANGELOG.md`. Highlights: Unity 6000.3 becomes the lowest supported Editor; the four screen effects work in a player build through the package's `ScreenEffectShaders.asset`; and the unused `MU3LIBRARY_URP_SUPPORT` define symbol and the script-less Editor assembly definitions are removed.

## [0.3.0] - 2026-08-17

- See `urp/0.3.0` in the repository root `CHANGELOG.md`. Highlights: `ScreenEffectManager` implements `IDisposable`, and `UnregisterEffectAll<TEffect>()` matches effect types again.

## [0.2.1] - 2026-08-07

- See `urp/0.2.1` in the repository root `CHANGELOG.md`.
