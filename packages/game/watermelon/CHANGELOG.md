# Changelog — Mu3 Library Game - Watermelon

Release history for `com.github.doqltl179.mu3library.game.watermelon`.

Detailed per-release notes live in the repository root `CHANGELOG.md` under the `game/watermelon/x.y.z` tags; this file marks the package-local view of them.

## [Unreleased]

## [0.8.3] - 2026-12-25

- See `game/watermelon/0.8.3` in the repository root `CHANGELOG.md`. Highlights: the board picture stays on the walls and the touch area, with a `BoardArea.Pivot` other than the center and after the screen was rotated or resized.

## [0.8.2] - 2026-12-24

- See `game/watermelon/0.8.2` in the repository root `CHANGELOG.md`. Highlights: the package now needs Base 0.33.0 or later, so update the two together; the board stops only its own BGM on an `AudioManager` it shares with the project; and an item handed out while the player already presses the board appears under the pointer.

## [0.8.1] - 2026-11-22

- See `game/watermelon/0.8.1` in the repository root `CHANGELOG.md`. Highlights: the package no longer depends on the URP package, so a Built-in project installs Base and Watermelon Game only; the public API is unchanged.

## [0.8.0] - 2026-11-20

- See `game/watermelon/0.8.0` in the repository root `CHANGELOG.md`. Highlights: the package folder moved to `packages/game/watermelon`, so its Git URL takes `?path=packages/game/watermelon`; the assembly references `Mu3Library.Foundation` instead of `Mu3Library.DI`, so the package needs Base 0.29.0 or later; and the Watermelon Game sample is removed.

## [0.7.0] - 2026-10-31

- See `game/watermelon/0.7.0` in the repository root `CHANGELOG.md`. Highlights: Unity 6000.3 becomes the lowest supported Editor; `InputHandler` reads the input backend Active Input Handling enables, and a press over UI no longer starts a board drag; a drag taken away or interrupted by a focus loss is canceled through the new `OnTouchCanceled` and `OnDragCancel`; and the board stops its remaining steps once an event handler ends or prepares the game again.

## [0.6.0] - 2026-08-17

- See `game/watermelon/0.6.0` in the repository root `CHANGELOG.md`. Highlights: the mouse drives `InputHandler` like a touch, so the game plays in the editor and on desktop, and an edit-mode test suite covers `BoardCommandRunner`.

## [0.5.0] - 2026-08-16

- See `game/watermelon/0.5.0` in the repository root `CHANGELOG.md`. Highlights: the board-relative resize sizes the item collider instead of the sprite, so an item index keeps its contact area in every configuration, plus `BoardItemInfo.ColliderOffset` and `BoardItemScaleRule.GetBoardContactDiameter` (breaking: `GetBoardScale` takes a `BoardItemInfo`).

## [0.4.0] - 2026-08-15

- See `game/watermelon/0.4.0` in the repository root `CHANGELOG.md`. Highlights: the `BoardController` events a project drives its UI from, `BoardMergeInfo` and `CountMerge(BoardMergeInfo)`, and the removal of `SetBoareConfig` and the "board world normalized" conversions (breaking).

## [0.3.0] - 2026-08-09

- See `game/watermelon/0.3.0` in the repository root `CHANGELOG.md`. Highlights: the public board command queue with `IBoardCommandContext`, lifecycle-based `BoardCommand`, flow, item, and score commands, a `MergingCommand` shared by the board and projects, and optional board sounds played through `AudioManager`.

## [0.2.0] - 2026-08-08

- See `game/watermelon/0.2.0` in the repository root `CHANGELOG.md`. Highlights: `SetBoardConfig`, the drop interval and board-relative fall, board snapshots, the next-item preview, the split of `BoardArea` into single-purpose parts, and fixes to merging, pooling, and game-end detection.

## [0.1.1] - 2026-08-07

- See `game/watermelon/0.1.1` in the repository root `CHANGELOG.md`. Highlights: optional `ParticleHandler` merge effects.

## [0.1.0] - 2026-08-07

- See `game/watermelon/0.1.0` in the repository root `CHANGELOG.md`. Highlights: the first release of the `Mu3Library.Game.WatermelonGame` runtime assembly and its playable sample.
