---
id: csharp
title: C#
kind: language
applies_to: ["**/*.cs"]
related: [aspnet-core, unity]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://learn.microsoft.com/en-us/dotnet/csharp/", "https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/", "https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15", "https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/configure-language-version", "https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-versioning", "https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/overview", "https://learn.microsoft.com/en-us/dotnet/core/tools/global-json", "https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core", "https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-version-history", "https://learn.microsoft.com/en-us/dotnet/api/system.timeprovider", "https://docs.unity.com/en-us/engine/current/manual/programming-environment/overview-of-dot-net-in-unity/csharp-compiler", "https://docs.unity.com/en-us/engine/current/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support", "https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/overview-of-dot-net-in-unity/csharp-compiler", "https://docs.unity.com/en-us/engine/7000.0/manual/programming-environment/overview-of-dot-net-in-unity/dotnet-profile-support", "https://docs.unity.com/en-us/engine/current/manual/programming-environment/environment-and-tools/scripting-ide-support", "https://docs.unity.com/en-us/engine/current/manual/programming-environment/script-compilation/conditional-compilation/custom-scripting-symbols", "https://docs.unity.com/en-us/engine/current/manual/programming-environment/script-compilation/roslyn-analyzers", "https://docs.unity.com/en-us/engine/current/manual/programming-environment/script-compilation/roslyn-analyzers/analyzer-scope-and-diagnostics", "https://docs.unity.com/en-us/engine/current/manual/scripting/programming-distribute-work-threads/async-await-support/async-awaitable-introduction", "https://docs.unity.com/en-us/engine/current/manual/scripting/programming-distribute-work-threads/async-await-support/async-awaitable-continuations", "https://docs.unity.com/en-us/engine/current/script-reference/unityengine/monobehaviour/destroycancellationtoken", "https://docs.unity.com/en-us/engine/current/script-reference/unityengine/application/exitcancellationtoken"]
---

# C#

## Detect
- Unity project (`Assets/`, `ProjectSettings/ProjectVersion.txt`, `*.asmdef`): Unity's compiler, C# version, and .NET API level apply, not the .NET SDK's; follow the `unity` pack. Write only the C# that Unity compiles: no syntax newer than its C# version and none of the features it rejects (see «Version Notes»). Never use `record` for a type Unity serializes; Unity serialization does not support records.
- In a Unity project, drop these defaults of this pack: `record` for immutable data; `TimeProvider`, unless the project already includes `Microsoft.Bcl.TimeProvider` (inject a clock interface instead); and the `dotnet` commands in «Verify», replaced by the `unity` pack's «Verify». Nullable reference types follow the project instead of «Conventions»: keep `#nullable enable` per file, or `-nullable` in `Assets/csc.rsp`, where the project already uses it, and leave them off where it uses neither.
- In a Unity project, Unity generates and maintains the `.sln` and `.csproj` files for IDEs; read settings from what Unity compiles with instead. `Assets/csc.rsp` holds project-wide compiler options (the Unity Manual documents `-define:`); Unity reads it at startup, and a running Editor applies a change on the next recompile; batch mode cannot trigger one, so the file must be in place before a batch run starts. Analyzer severities come from `.ruleset` files (`Default.ruleset` or `<predefined assembly>.ruleset` in the `Assets` root, a custom assembly's beside its `.asmdef`) or an `.editorconfig` at the project root, and analyzers and source generators are imported as managed plug-ins.
- SDK version from `global.json` (`sdk.version`, `rollForward`); target frameworks from `<TargetFramework>`/`<TargetFrameworks>` in `*.csproj`.
- Solution file `*.sln` or `*.slnx`; shared settings in `Directory.Build.props`/`.targets`; central package versions in `Directory.Packages.props`.
- Project flags: `<Nullable>`, `<LangVersion>`, `<TreatWarningsAsErrors>`, `<ImplicitUsings>`; analyzer packages and `.editorconfig` severities.
- Test framework from package references: xUnit, NUnit, or MSTest.

## Conventions
- Keep nullable reference types enabled; model absence with `?` and check before use. Use the `!` operator only with a comment proving the value is non-null.
- Async all the way: return `Task`/`ValueTask`, accept and forward a `CancellationToken`, suffix method names with `Async`. Use `async void` only for event handlers.
- In a Unity project, choose the return type by use: `Awaitable` for code awaited once that mostly completes asynchronously and needs Unity's main thread or frame timing (`Update`, `FixedUpdate`); `Task` when a result is awaited more than once or by several consumers; `ValueTask` for high-throughput code that mostly completes synchronously. Unity pools `Awaitable` instances, so never await one instance twice: the behavior is undefined (exceptions, deadlocks). A `Task` continuing on the main thread waits for the next frame's `Update`; an `Awaitable` continues in the frame it completes. `Awaitable` exists only from the versions in the `unity` pack's «Version Notes».
- In a Unity project, `Start` may be `async void` or `async Awaitable`. Never make per-frame functions (`Update`, `FixedUpdate`, `LateUpdate`) async: each frame starts another run while earlier ones are still awaiting. Leaving Play Mode does not stop background work, so pass `Application.exitCancellationToken`, or `destroyCancellationToken` for work that must end with its `MonoBehaviour`.
- Dispose `IDisposable` with `using` declarations or statements; `await using` for `IAsyncDisposable`.
- Use `record` for immutable data; pattern matching and switch expressions for branching on shape.
- Rethrow with `throw;`, not `throw ex;`, to keep the stack trace; catch the narrowest exception type.
- Format and parse machine-readable text with `CultureInfo.InvariantCulture`; compare identifiers with `StringComparison.Ordinal`.
- Store timestamps as UTC `DateTimeOffset`; inject `TimeProvider` for testable time.
- With central package management, put versions in `Directory.Packages.props` and version-less `<PackageReference>` items in projects.
- Follow the existing namespace style (file-scoped or block) and `using` placement.

## Verify
- Build: `commands.build`, or `dotnet build`; analyzers run during build, so add no new warnings.
- Format: `commands.format`, or `dotnet format --verify-no-changes`.
- Tests: `commands.test`, or `dotnet test`; narrow with `--filter "FullyQualifiedName~Namespace.ClassTests"`.

## Pitfalls
- `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` on a task deadlocks under a synchronization context and starves the thread pool; `await` instead.
- Enumerating a LINQ `IEnumerable` twice re-runs the query; materialize with `ToList()` when reused.
- Creating and disposing an `HttpClient` per request exhausts sockets; share one instance or use `IHttpClientFactory`.
- `DateTime.Now` in server code is local and ambiguous; use `DateTimeOffset.UtcNow` or the injected `TimeProvider`.
- Mutating a copy of a mutable struct silently drops the change; make structs `readonly`.
- Fire-and-forget tasks lose their exceptions; await them or hand them to an owner that observes failures.
- Editing generated files (`*.g.cs`, `*.Designer.cs`, anything under `obj/`); change the generator input.

## Version Notes
- The default C# version follows the target framework: .NET 11 → C# 15, .NET 10 → C# 14, .NET 9 → C# 13, .NET 8 → C# 12; do not set `<LangVersion>` above the framework's default. Use C# 15 features (for example union types, closed hierarchies, `[with(...)]` collection expression arguments) only in projects that target `net11.0` (as of 2026-12, per learn.microsoft.com language-versioning and What's new in C# 15).
- Even-numbered .NET releases are LTS (three years) and odd-numbered are STS (two years). .NET 10 (LTS) and .NET 11 (STS, released 2026-11-10) are both supported until 2028-11-14; .NET 8 and .NET 9 have been out of support since 2026-11-10. Check `global.json` and `<TargetFramework>` before assuming a version (as of 2026-12, per dotnet.microsoft.com support policy).
- `TimeProvider` is built in from .NET 8; .NET Standard 2.0 and .NET Framework 4.6.2+ targets get it from the `Microsoft.Bcl.TimeProvider` package. Without that package on older targets, inject a clock interface instead (as of 2026-12, per learn.microsoft.com TimeProvider API reference).
- Unity 6 (`6000.0` through `6000.7`) compiles with Roslyn at C# 9, so C# 10+ syntax such as file-scoped namespaces does not compile. Its API level is .NET Standard 2.1 (default) or .NET Framework 4.8; neither includes `TimeProvider`. These C# 9 features fail to compile too: init-only setters, covariant return types, module initializers, suppressing the `localsinit` flag, and extensible calling conventions for unmanaged function pointers. Full record support needs `System.Runtime.CompilerServices.IsExternalInit` declared in the project (as of 2026-12, per the Unity Manual C# compiler and .NET API compatibility pages and the C# version history).
- The Unity 7.0 beta (`7000.0`) compiles with C# 14 against .NET 10 when the build target is Windows, macOS, Linux, Android, iOS, tvOS, visionOS, Web, or QNX, and stays at C# 9 for the others, such as Universal Windows Platform and Embedded Linux. Code that also builds for those, or on Unity 6, uses only C# 9 or puts newer code inside `#if NET10_0_OR_GREATER`, and declares `IsExternalInit` inside `#if !NET`. Its manual still lists the C# 9 features above as unsupported (as of 2026-12, per the Unity Manual 7000.0 C# compiler and .NET API compatibility pages).
