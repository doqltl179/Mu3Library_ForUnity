---
id: swiftui
title: SwiftUI
kind: framework
applies_to: []
related: [swift]
volatility: volatile
reviewed: 2026-10-09
sources: ["https://developer.apple.com/documentation/swiftui", "https://developer.apple.com/documentation/observation", "https://developer.apple.com/documentation/swiftui/migrating-from-the-observable-object-protocol-to-the-observable-macro", "https://developer.apple.com/documentation/updates/swiftui", "https://www.swift.org/blog/"]
---

# SwiftUI

## Detect
- Deployment target per platform in the Xcode project (`IPHONEOS_DEPLOYMENT_TARGET`, `MACOSX_DEPLOYMENT_TARGET`) or `platforms:` in `Package.swift`; it decides which APIs need `if #available`.
- Swift language mode and concurrency checking (`SWIFT_VERSION`, `SWIFT_STRICT_CONCURRENCY`) and the target's default actor isolation setting.

## Conventions
- Preserve identity: `ForEach` over `Identifiable` data or a stable `id:` key path; change `.id(_:)` only to reset a view on purpose. Prefer a modifier with a conditional value over `if`/`else` branches that swap views and reset their state.
- Provide `#Preview` blocks with in-memory sample data; previews must not hit the network.
- Use `Label`, text-bearing `Button`s, and text styles (`.font(.body)`) so VoiceOver and Dynamic Type work; add `.accessibilityLabel`, `.accessibilityHint`, and `.accessibilityElement(children:)` for custom controls.

## Version Notes
- `@Observable` needs iOS 17 / macOS 14; `NavigationStack` needs iOS 16 / macOS 13 and deprecates `NavigationView`; `#Preview` needs Xcode 15 (as of 2026-10, per developer.apple.com/documentation).
- Swift 6 language mode reports data races as errors; Swift 6.2 adds per-target default actor isolation (SE-0466), which new Xcode 26 projects may set to `MainActor` (as of 2026-10, per swift.org). Check build settings before adding isolation annotations.
