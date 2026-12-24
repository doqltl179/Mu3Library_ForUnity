# Changelog — Mu3 Library (Base)

Release history for `com.github.doqltl179.mu3library.base`.

Detailed per-release notes live in the repository root `CHANGELOG.md` under the `base/x.y.z` tags; this file marks the package-local view of them.

## [Unreleased]

## [0.34.0] - 2026-12-25

- See `base/0.34.0` in the repository root `CHANGELOG.md`. Highlights: `ReloadSingleScene()` and `ReloadSingleSceneAsync()` load the current scene again, for example to restart a level; the `Mu3Library/Update Package` menu moves packages that were installed at a release tag to their latest release; and four README samples (WebRequest, voice, state sync, debug console) are corrected.

## [0.33.0] - 2026-12-24

- See `base/0.33.0` in the repository root `CHANGELOG.md`. Highlights: fixes across Audio, Scene Loader, Multiplayer state sync, MVP, Debug Console, and Particle, and in the Resources Path Exporter; `IAudioManager.StopBgmPlaylist(clips)` stops the BGM only while the playlist started with that same array runs; and an awaited scene command that a preloaded scene holds back returns `false` at once with `SceneCommandRejectReason.ActivationPending` instead of never returning.

## [0.32.0] - 2026-11-22

- See `base/0.32.0` in the repository root `CHANGELOG.md`. Highlights: a save system that saves and loads a game in sections (`Mu3Library.Save`), host-kept saves of multiplayer sessions that the host can share with another player (`Mu3Library.SessionSave`), an in-game debug console with developer and player commands (`Mu3Library.DebugConsole`), state sync within a byte budget per player and tick (`Mu3Library.Multiplayer.Sync`), and a state machine for game flows (`Mu3Library.States`); the packet format is unchanged, so this version still meets players on 0.31.0.

## [0.31.0] - 2026-11-22

- See `base/0.31.0` in the repository root `CHANGELOG.md`. Highlights: the host of a multiplayer game begins another load phase within the game with `BeginLoadPhase` and waits again for every player to load, so the packet format version is now 7 and every player of a game updates together; and voice for sessions through the optional `IVoiceBackend`, `VoicePlayer`, and the host's `SetRelayFilter`, with the local backend recording the default microphone.

## [0.30.0] - 2026-11-20

- See `base/0.30.0` in the repository root `CHANGELOG.md`. Highlights: the **Multiplayer** sample is removed, so Base ships no sample; a copy a project imported earlier stays in its `Assets/Samples` folder.

## [0.29.0] - 2026-11-20

- See `base/0.29.0` in the repository root `CHANGELOG.md`. Highlights: `NotificationManager`, `InputSystemManager`, `LocalizationManager`, `AddressablesManager`, the DI container with `CoreBase` and `CoreRoot`, and `SteamBackend` moved out of Base into six new packages, which a project that uses them installs with Base; the package folder moved to `packages/base`, so its Git URL takes `?path=packages/base`; the DI contracts moved to `Mu3Library.Foundation`, which an assembly definition that uses them through `Mu3Library.DI` adds as a reference; the Steam assembly and namespace are renamed to `Mu3Library.Steam.Multiplayer`; and the Template, Attribute, and UtilWindow samples and the default materials and textures are removed.

## [0.28.0] - 2026-11-15

- See `base/0.28.0` in the repository root `CHANGELOG.md`. Highlights: the new `Mu3Library.Multiplayer` assembly runs player-hosted sessions, where one player's machine hosts and the others find it through a lobby, with lobbies, ready checks, session rules, and game messages through the host; with Steamworks.NET installed, `SteamBackend` runs them on Steam lobbies and Valve's relays, and `LocalNetwork.CreateMachineWide` lets editors and player builds on one computer play together without Steam; the new **Multiplayer** sample shows each flow; a required `[Inject]` property without a setter, `readonly` field, or `static` member now fails injection instead of staying null; and DI works in a player built with Managed Stripping Level Medium or High.

## [0.27.0] - 2026-10-31

- See `base/0.27.0` in the repository root `CHANGELOG.md`. Highlights: Unity 6000.3 becomes the lowest supported Editor; MVP view animations and audio fades run on unscaled time by default, with the new `TimeMode` to choose the clock; a failed Addressables scene load reaches `ISceneLoaderEventBus.OnSceneLoadFailed`, and catalog updates can clean the bundle cache (a class that implements `IAddressablesManager` itself has to add the new overloads); the package compiles on Unity 6.5 and later; and the Template sample shrinks from 30.4 MiB to 15.7 MiB.

## [0.26.0] - 2026-08-17

- See `base/0.26.0` in the repository root `CHANGELOG.md`. Highlights: the new optional `Mu3Library.Notifications` assembly wrapping the Mobile Notifications package's unified `NotificationCenter` — initialization, permission requests, scheduling, cancels, badge clearing, the opened-from notification, a received-notification event bus, and UniTask async variants; compiled only on Android/iOS/Editor while `com.unity.mobile.notifications` is installed.

## [0.25.0] - 2026-08-17

- See `base/0.25.0` in the repository root `CHANGELOG.md`. Highlights: Foundation logging bridge (`Mu3Logger`), audio mixer routing/ducking/persisted volumes and an audio UniTask surface, Localization AssetTable loading, MVP `OpenAsync`/`CloseAsync`, WebRequest PUT/PATCH/DELETE with backoff/cancellation/progress, type-aware Addressables caching, and `Container.CreateScope()` becoming internal (breaking).

## [0.24.1] - 2026-08-16

- See `base/0.24.1` in the repository root `CHANGELOG.md`.
