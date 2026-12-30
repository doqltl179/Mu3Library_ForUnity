---
id: unreal
title: Unreal Engine
kind: framework
applies_to: ["**/Source/**/*.cpp", "**/Source/**/*.h", "**/*.Build.cs", "**/*.Target.cs", "**/*.uproject", "**/*.uplugin"]
related: [cpp]
volatility: volatile
reviewed: 2026-10-09
sources: ["https://dev.epicgames.com/documentation/en-us/unreal-engine", "https://dev.epicgames.com/documentation/en-us/unreal-engine/epic-cplusplus-coding-standard-for-unreal-engine", "https://dev.epicgames.com/documentation/en-us/unreal-engine/using-live-coding-to-recompile-unreal-engine-applications-at-runtime", "https://dev.epicgames.com/documentation/unreal-engine/whats-new"]
---

# Unreal Engine

## Detect
- Engine version: `EngineAssociation` in `<Project>.uproject`, either a version such as `5.4` or a GUID/empty value for a source-built engine registered on the machine. Use that engine for every build.

## Conventions
- Check objects with `IsValid(Obj)`, which also rejects objects pending destruction.
- Expose to Blueprints deliberately: `BlueprintCallable`, `BlueprintPure`, `BlueprintImplementableEvent`, `BlueprintNativeEvent` (implement `<Name>_Implementation`), and property specifiers (`EditAnywhere`, `VisibleAnywhere`, `BlueprintReadOnly`, `BlueprintReadWrite`). Keep core and performance-critical logic in C++; Blueprints configure and compose.
- When renaming or removing a reflected class, property, function, or enum that assets use, add a `[CoreRedirects]` entry in `Config/DefaultEngine.ini` (`+ClassRedirects`, `+PropertyRedirects`, `+FunctionRedirects`, `+EnumRedirects`) so saved assets still load.
- Disable ticking (`PrimaryActorTick.bCanEverTick = false`) on actors and components that do not need it.

## Verify
- Build the editor target with UnrealBuildTool: `Engine/Build/BatchFiles/Build.bat <Project>Editor Win64 Development -Project="<path>.uproject" -WaitMutex` (`Engine/Build/BatchFiles/Mac/Build.sh` or `Linux/Build.sh` elsewhere). Close the Editor first; the build fails while Live Coding is active.
- Cook and package: `Engine/Build/BatchFiles/RunUAT.bat BuildCookRun -project="<path>.uproject" -platform=<Platform> -clientconfig=Development -build -cook -stage -pak` (`RunUAT.sh` on Mac and Linux).
- Automation tests: `UnrealEditor-Cmd "<path>.uproject" -ExecCmds="Automation RunTests <Filter>; Quit" -unattended -nopause -nullrhi -log`; drop `-nullrhi` for tests that need rendering; list test names with `Automation List`.

## Pitfalls
- Relying on Live Coding after header, reflection, or constructor changes: constructor defaults do not update existing instances and large structural changes can crash. Close the Editor and do a full build. Do not use Hot Reload.

## Version Notes
- UE5 binaries are `UnrealEditor`/`UnrealEditor-Cmd`; UE4 uses `UE4Editor`/`UE4Editor-Cmd` (as of 2026-10, per Epic docs).
- `TObjectPtr<T>` is the recommended type for `UPROPERTY` object pointer members in UE5 (as of 2026-10, per Epic docs).
- Live Coding with Object Reinstancing is the default in UE5; Hot Reload is used only when Live Coding is disabled (as of 2026-10, per Epic Live Coding docs).
