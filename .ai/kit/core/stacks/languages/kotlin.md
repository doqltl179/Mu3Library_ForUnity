---
id: kotlin
title: Kotlin
kind: language
applies_to: ["**/*.kt", "**/*.kts"]
related: [java, jetpack-compose, spring-boot]
volatility: volatile
reviewed: 2026-10-09
sources: ["https://kotlinlang.org/docs/home.html", "https://kotlinlang.org/docs/releases.html", "https://kotlinlang.org/docs/coroutines-guide.html", "https://kotlinlang.org/docs/gradle.html", "https://developer.android.com/build/migrate-to-ksp"]
---

# Kotlin

## Conventions
- Make `suspend` functions main-safe: move blocking work into `withContext(Dispatchers.IO)` (CPU work into `Dispatchers.Default`); inject dispatchers so tests can replace them.
- Never swallow `CancellationException`: when catching `Exception` around suspend calls, rethrow it or call `ensureActive()`.
- Expose `Flow`/`StateFlow` from public API, not mutable flows.

## Pitfalls
- Upgrading Kotlin without checking KSP and other compiler-plugin compatibility breaks the build; upgrade them together.

## Version Notes
- Kotlin 2.0+ uses the K2 compiler by default, and the Compose compiler is the Kotlin Gradle plugin `org.jetbrains.kotlin.plugin.compose`, versioned with Kotlin (as of 2026-10, per kotlinlang.org).
- kapt is in maintenance mode; prefer KSP when the processor supports it (Android Data Binding still needs kapt) (as of 2026-10, per developer.android.com/build/migrate-to-ksp).
