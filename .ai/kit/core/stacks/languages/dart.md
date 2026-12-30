---
id: dart
title: Dart
kind: language
applies_to: ["**/*.dart"]
related: [flutter]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://dart.dev/language", "https://dart.dev/effective-dart", "https://dart.dev/tools/pub/pubspec", "https://dart.dev/tools/pub/workspaces", "https://dart.dev/tools/dart-format", "https://dart.dev/resources/language/evolution", "https://github.com/dart-lang/sdk/blob/main/CHANGELOG.md", "https://pub.dev/packages/build_runner/changelog"]
---

# Dart

## Detect
- `pubspec.yaml`: the lower bound of `environment.sdk` sets the language version. A `flutter` SDK dependency means Flutter: use the `flutter` tool and the `flutter` pack.

## Conventions
- Await every `Future`; wrap intentional fire-and-forget calls in `unawaited(...)` from `dart:async`.

## Verify
- Format: `commands.format`, or `dart format --output=none --set-exit-if-changed <changed paths>`.

## Version Notes
- Dart 3 requires sound null safety; records, patterns, sealed classes, and class modifiers need language version 3.0+ (as of 2026-12, per dart.dev).
- Promotion of private `final` fields needs 3.2+; pub workspaces need 3.6+ (as of 2026-12, per dart.dev).
- From language version 3.7, `dart format` uses the tall style and its output depends on each package's language version; format only the files you change (as of 2026-12, per dart.dev).
- build_runner 2.7.0 and later ignore `--delete-conflicting-outputs` (`-d`) and always delete conflicting outputs without asking (as of 2026-12, per the build_runner changelog).
