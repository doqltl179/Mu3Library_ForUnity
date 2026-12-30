---
id: jetpack-compose
title: Jetpack Compose
kind: framework
applies_to: []
related: [kotlin]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://developer.android.com/compose", "https://developer.android.com/develop/ui/compose/setup-compose-dependencies-and-compiler", "https://developer.android.com/jetpack/androidx/releases/compose", "https://developer.android.com/develop/ui/compose/performance/stability", "https://developer.android.com/develop/ui/compose/testing", "https://developer.android.com/develop/ui/compose/testing/migrate-v2", "https://kotlinlang.org/docs/compose-compiler-migration-guide.html"]
---

# Jetpack Compose

## Detect
- Compose BOM (`androidx.compose:compose-bom`) and Kotlin versions in `gradle/libs.versions.toml` or `build.gradle.kts`; the Compose compiler plugin (`org.jetbrains.kotlin.plugin.compose`) on Kotlin 2.0+.
- Compiler stability settings: `stabilityConfigurationFile`, compiler reports or metrics options.
- Tests: `ui-test-junit4` rules (imported from `androidx.compose.ui.test.junit4` for v1, `androidx.compose.ui.test.junit4.v2` for v2), Robolectric, and screenshot tooling (for example Paparazzi, Roborazzi, or Compose Preview Screenshot Testing).

## Conventions
- Expose screen state from the ViewModel as `StateFlow` and collect it with `collectAsStateWithLifecycle()`; below the screen pass state and lambdas, not the ViewModel.
- Model UI state with immutable `val` properties and immutable collections; add `@Immutable` or `@Stable` only when the contract truly holds.
- Defer reads of fast-changing state to later phases with lambda modifiers (`Modifier.offset { }`, `drawBehind { }`).
- Previews: annotate stateless composables with `@Preview` and fake data (`@PreviewParameter`); never construct ViewModels in previews.

## Verify
- Compose tests use `createComposeRule()` (the v2 one in new tests, «Version Notes»), find nodes by semantics (`onNodeWithText`, `onNodeWithContentDescription`, `onNodeWithTag` with `Modifier.testTag`), then act (`performClick()`) and assert.
- For recomposition problems, read the Compose compiler reports for unstable parameters before adding annotations.

## Pitfalls
- A v2 Compose test that starts a coroutine itself, for example by calling a ViewModel function, and right away asserts on plain state such as `viewModel.state.value` sees the old value; call `waitForIdle()` or assert inside `runOnIdle { }` first. Finders and node assertions already wait. `runTest` around a `createComposeRule()` test adds a second clock; use `runComposeUiTest` instead.

## Version Notes
- From Kotlin 2.0 the Compose compiler ships with Kotlin: apply `org.jetbrains.kotlin.plugin.compose` at the Kotlin version; strong skipping is on by default since Kotlin 2.0.20 (as of 2026-12, per kotlinlang.org and developer.android.com).
- The v1 test APIs (`createComposeRule`, `createAndroidComposeRule`, and `createEmptyComposeRule` in `androidx.compose.ui.test.junit4`; `runComposeUiTest` in `androidx.compose.ui.test`) are deprecated. From ui-test 1.11 import the same names from `androidx.compose.ui.test.junit4.v2` and `androidx.compose.ui.test.v2`. v1 runs launched coroutines immediately (`UnconfinedTestDispatcher`); v2 queues them until the test clock advances (`StandardTestDispatcher`), and with auto-advance off `mainClock.scheduler.runCurrent()` runs what is due now. From Compose UI 1.13 settings such as `effectContext` go through `ComposeUiTestConfig`, and each v2 test starts in touch input mode unless its `inputMode` says otherwise (as of 2026-12, per developer.android.com/develop/ui/compose/testing/migrate-v2).
- Align Compose library versions through the BOM; check the BOM mapping before upgrading a single artifact (as of 2026-12, per developer.android.com/develop/ui/compose/setup-compose-dependencies-and-compiler).
