---
id: flutter
title: Flutter
kind: framework
applies_to: ["**/lib/**/*.dart"]
related: [dart]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://docs.flutter.dev/", "https://docs.flutter.dev/release/release-notes", "https://docs.flutter.dev/release/breaking-changes", "https://docs.flutter.dev/release/breaking-changes/material-ui-and-cupertino-ui", "https://pub.dev/packages/material_ui", "https://pub.dev/packages/cupertino_ui", "https://pub.dev/packages/build_runner/changelog", "https://dart.dev/tools/linter-rules"]
---

# Flutter

## Detect
- SDK constraints in `pubspec.yaml` (`environment: sdk`, `flutter`); a pin in `.fvmrc` or `.fvm/` means run `fvm flutter` instead of `flutter`.
- Design library, from the imports of the package you change: `package:material_ui/material_ui.dart` and `package:cupertino_ui/cupertino_ui.dart` are the standalone packages (`material_ui` and `cupertino_ui` in `pubspec.yaml`); `package:flutter/material.dart` and `package:flutter/cupertino.dart` are the libraries inside the SDK. New code imports the ones already used there; moving to the standalone packages is a change of its own (see «Version Notes»). From Flutter 3.50 the SDK's libraries report `deprecated_member_use`; in a package that has not moved this is expected, so never switch single files to silence it.

## Conventions
- Compose UI from small widget classes rather than methods that return widgets; classes get their own element, rebuild boundary, and `const` support.
- Take colors and text styles from `Theme.of(context)`; give icon-only buttons a `tooltip` or `Semantics` label.

## Verify
- After editing annotated sources, regenerate: `dart run build_runner build` (before build_runner 2.7.0, add `--delete-conflicting-outputs`).
- Golden tests (`matchesGoldenFile`) depend on platform fonts and rendering; run them on the platform that produced the goldens, and update with `flutter test --update-goldens` only for intended visual changes.

## Pitfalls
- `MediaQuery.of(context)` rebuilds on every media change; use the specific accessor such as `MediaQuery.sizeOf(context)`.
- Mixing the SDK's design libraries with `material_ui` or `cupertino_ui` in one app: Dart treats their classes of the same name as different types, so a `ColorScheme` of one does not fit a parameter of the other, and a widget of one does not find the `Material`, `Scaffold`, or `ScaffoldMessenger` of the other above it. Test in debug mode, where a missing ancestor fails as, for example, "No Material widget found"; a release build often fails only when a user taps the widget. A theme that does not match reports no error in either mode: the widget falls back to the default light theme.
- Upgrading a dependency to the version that moved to `material_ui` while the app still uses the SDK's libraries causes the same failures, plus "No MaterialLocalizations found" in debug mode, and the compatibility bridge does not help in that direction. Stay on the dependency's previous major version until the app moves.

## Version Notes
- From Flutter 3.50 the Material and Cupertino libraries inside the SDK are deprecated, after being frozen in 3.44. Current versions of their replacements, `material_ui` and `cupertino_ui`, need Flutter 3.47+ (as of 2026-12, per the migration guide on docs.flutter.dev and pub.dev).
- To move an app, run `dart fix --apply --code=migrate_design_widgets`, add the packages with `flutter pub add` when the fix did not, and remove `flutter_localizations` imports that become ambiguous, or restrict them with `show GlobalWidgetsLocalizations` where a file needs that class (`GlobalMaterialLocalizations` now comes from `material_ui`). While a dependency still uses the SDK's libraries, `MaterialUiCompatibilityBridge` in `MaterialApp.builder` passes it theme and localizations, but neither ancestor widgets nor matching types; upgrade that dependency. Regenerate localizations with Flutter 3.50.2 or later: before that, `flutter gen-l10n` generates the SDK's delegates, and `AppLocalizations.localizationsDelegates` fails at runtime for locales other than English. Until you can upgrade, pass `AppLocalizations.delegate` and `...GlobalMaterialLocalizations.delegates` instead (as of 2026-12, per the migration guide on docs.flutter.dev).
- Material 3 is the default theme since Flutter 3.16; `Color.withOpacity` is deprecated in favor of `withValues(alpha: ...)`; `WillPopScope` is replaced by `PopScope`; `MaterialState*` types are renamed `WidgetState*` (as of 2026-12, per docs.flutter.dev/release/breaking-changes). Check the SDK constraint before using the newer API.
