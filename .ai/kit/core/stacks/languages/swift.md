---
id: swift
title: Swift
kind: language
applies_to: ["**/*.swift"]
related: [swiftui]
volatility: volatile
reviewed: 2026-10-09
sources: ["https://www.swift.org/documentation/", "https://docs.swift.org/swift-book/documentation/the-swift-programming-language/", "https://www.swift.org/migration/documentation/migrationguide/", "https://developer.apple.com/documentation/testing", "https://www.swift.org/blog/"]
---

# Swift

## Detect
- Build system: `Package.swift` → SwiftPM; `*.xcodeproj`/`*.xcworkspace` → Xcode; `Podfile` → CocoaPods. A generator spec (`project.yml` for XcodeGen, `Project.swift` for Tuist) means: edit the spec, then regenerate.
- Concurrency checking per target: language mode (`swiftLanguageModes`, `SWIFT_VERSION`), `SWIFT_STRICT_CONCURRENCY`, enabled upcoming features, and default actor isolation settings.

## Version Notes
- Swift 6 language mode makes data-race safety diagnostics errors; Swift 5 mode reports them as warnings when strict checking is enabled (as of 2026-10, per swift.org migration guide).
- Swift 6.2 adds opt-in default `@MainActor` isolation per module and `@concurrent` for explicitly running off the actor; check target settings before assuming where nonisolated async code runs (as of 2026-10, per swift.org blog).
- `swift format` ships with the toolchain from Swift 6; Swift Testing ships with Swift 6 toolchains and Xcode 16+ (as of 2026-10, per swift.org).
