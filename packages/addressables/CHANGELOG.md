# Changelog — Mu3 Library Addressables

Release history for `com.github.doqltl179.mu3library.addressables`.

Detailed per-release notes live in the repository root `CHANGELOG.md` under the `addressables/x.y.z` tags; this file marks the package-local view of them.

## [Unreleased]

## [0.3.1] - 2026-12-25

- See `addressables/0.3.1` in the repository root `CHANGELOG.md`. Highlights: the README and the documentation comments say that the callbacks of an initialization also come after one that failed; the code is unchanged.

## [0.3.0] - 2026-12-24

- See `addressables/0.3.0` in the repository root `CHANGELOG.md`. Highlights: an awaited load or download that fails throws the exception Addressables reports, so code that checked an awaited result for null has to catch it instead; and the Addressable Group Data Exporter writes scripts that compile when a name collides with one it adds.

## [0.2.0] - 2026-11-22

- See `addressables/0.2.0` in the repository root `CHANGELOG.md`. Highlights: `LoadAssetHandle` and `LoadAssetHandleAsync` hand each caller an `AssetHandle<T>`, and the last handle disposed releases the cached asset; a class of the game's own that implements `IAddressablesManager` adds the new members.

## [0.1.1] - 2026-11-22

- See `addressables/0.1.1` in the repository root `CHANGELOG.md`. Highlights: `LoadAssets` and `LoadAssetsAsync` hand each asset to the per-asset callback whether the assets were cached, still loading for an earlier call, or loaded anew.

## [0.1.0] - 2026-11-20

- See `addressables/0.1.0` in the repository root `CHANGELOG.md`. First release: `AddressablesManager`, its data types, and the Addressable Group Data Exporter drawer, which came with Base up to Base 0.28.0, in a package of its own.
