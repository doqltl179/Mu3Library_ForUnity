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
- Lint set in `analysis_options.yaml` (for example `flutter_lints`, `very_good_analysis`) and any custom rules.
- Design library, from the imports of the package you change: `package:material_ui/material_ui.dart` and `package:cupertino_ui/cupertino_ui.dart` are the standalone packages (`material_ui` and `cupertino_ui` in `pubspec.yaml`); `package:flutter/material.dart` and `package:flutter/cupertino.dart` are the libraries inside the SDK. New code imports the ones already used there; moving to the standalone packages is a change of its own (see «Version Notes»). From Flutter 3.50 the SDK's libraries report `deprecated_member_use`; in a package that has not moved this is expected, so never switch single files to silence it.
- State management from dependencies: `provider`, `flutter_riverpod`/`hooks_riverpod`, `flutter_bloc`, or plain `ChangeNotifier`/`ValueNotifier`. Use the one already there.
- Code generation: `build_runner` with `freezed`, `json_serializable`, or `riverpod_generator`, producing `*.g.dart` and `*.freezed.dart`.
- Routing (`go_router`, `auto_route`, or `Navigator`), platform folders (`android/`, `ios/`, `web/`, desktop), flavors, and monorepo tooling such as melos.

## Conventions
- Compose UI from small widget classes rather than methods that return widgets; classes get their own element, rebuild boundary, and `const` support.
- Use `const` constructors and `const` widget instances wherever all arguments are constant.
- Keep `build` pure and cheap: no I/O and no controller creation. Create controllers, focus nodes, and subscriptions in `initState`; release them in `dispose`.
- Use `StatelessWidget` unless the widget owns ephemeral UI state; keep app and shared state in the project's state-management solution.
- After any `await` in a `State` method, check `if (!mounted) return;` before using `context` or calling `setState`; elsewhere check `context.mounted`.
- Read providers per the library: `context.watch`/`ref.watch` in `build`, `context.read`/`ref.read` in callbacks.
- Build long or unbounded lists with `ListView.builder` or slivers; give reorderable items a `ValueKey` from the data.
- Run heavy computation off the UI isolate with `Isolate.run` or `compute`.
- Platform channels: define channel and method names once, keep Dart and native encoding symmetric, and handle `PlatformException` and `MissingPluginException`; use Pigeon when the project does.
- Take colors and text styles from `Theme.of(context)`; give icon-only buttons a `tooltip` or `Semantics` label.

## Verify
- `commands.lint` or `flutter analyze`; `dart format --output=none --set-exit-if-changed <changed paths>`.
- `commands.test` or `flutter test`; integration tests with `flutter test integration_test`.
- After editing annotated sources, regenerate: `dart run build_runner build` (before build_runner 2.7.0, add `--delete-conflicting-outputs`).
- Golden tests (`matchesGoldenFile`) depend on platform fonts and rendering; run them on the platform that produced the goldens, and update with `flutter test --update-goldens` only for intended visual changes.

## Pitfalls
- Using `BuildContext` after an async gap without a mounted check (lint `use_build_context_synchronously`) targets a disposed widget.
- Missing `dispose` for controllers, `FocusNode`s, timers, and stream subscriptions leaks memory and fires callbacks on dead widgets.
- A `ListView` or other scrollable inside a `Column` without `Expanded` or a bounded height throws an unbounded-constraints error.
- `MediaQuery.of(context)` rebuilds on every media change; use the specific accessor such as `MediaQuery.sizeOf(context)`.
- Mixing the SDK's design libraries with `material_ui` or `cupertino_ui` in one app: Dart treats their classes of the same name as different types, so a `ColorScheme` of one does not fit a parameter of the other, and a widget of one does not find the `Material`, `Scaffold`, or `ScaffoldMessenger` of the other above it. Test in debug mode, where a missing ancestor fails as, for example, "No Material widget found"; a release build often fails only when a user taps the widget. A theme that does not match reports no error in either mode: the widget falls back to the default light theme.
- Upgrading a dependency to the version that moved to `material_ui` while the app still uses the SDK's libraries causes the same failures, plus "No MaterialLocalizations found" in debug mode, and the compatibility bridge does not help in that direction. Stay on the dependency's previous major version until the app moves.
- Editing generated `*.g.dart` or `*.freezed.dart` files; change the source and rerun `build_runner`.
- Calling `setState` after `dispose` throws; guard with `mounted` and cancel async work in `dispose`.

## Version Notes
- From Flutter 3.50 the Material and Cupertino libraries inside the SDK are deprecated, after being frozen in 3.44. Current versions of their replacements, `material_ui` and `cupertino_ui`, need Flutter 3.47+ (as of 2026-12, per the migration guide on docs.flutter.dev and pub.dev).
- To move an app, run `dart fix --apply --code=migrate_design_widgets`, add the packages with `flutter pub add` when the fix did not, and remove `flutter_localizations` imports that become ambiguous, or restrict them with `show GlobalWidgetsLocalizations` where a file needs that class (`GlobalMaterialLocalizations` now comes from `material_ui`). While a dependency still uses the SDK's libraries, `MaterialUiCompatibilityBridge` in `MaterialApp.builder` passes it theme and localizations, but neither ancestor widgets nor matching types; upgrade that dependency. Regenerate localizations with Flutter 3.50.2 or later: before that, `flutter gen-l10n` generates the SDK's delegates, and `AppLocalizations.localizationsDelegates` fails at runtime for locales other than English. Until you can upgrade, pass `AppLocalizations.delegate` and `...GlobalMaterialLocalizations.delegates` instead (as of 2026-12, per the migration guide on docs.flutter.dev).
- Material 3 is the default theme since Flutter 3.16; `Color.withOpacity` is deprecated in favor of `withValues(alpha: ...)`; `WillPopScope` is replaced by `PopScope`; `MaterialState*` types are renamed `WidgetState*` (as of 2026-12, per docs.flutter.dev/release/breaking-changes). Check the SDK constraint before using the newer API.
