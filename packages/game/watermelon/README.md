# Mu3 Library Game - Watermelon

Reusable 2D Watermelon Game board runtime for Unity 6.3 and later. The runtime assembly is `Mu3Library.Game.WatermelonGame` and references `Mu3Library`, `Mu3Library.Foundation`, and `UnityEngine.UI`, and `Unity.InputSystem` while the Input System package is installed.

The package depends on no render pipeline package. It is developed and tested in a project that uses the Universal Render Pipeline (URP), and URP is the recommended render pipeline for projects that use this package.

## Runtime API

`BoardArea` fits a board sprite to a camera viewport with configurable padding, creates the left/right/bottom collision boundaries, and exposes board-local and board-screen normalized-position conversions with initialization-safe `Try...` variants.

`BoardController` coordinates falling items and merges through `BoardItem`, `BoardConfig`, and `BoardItemsConfig`. Call `SetBoardConfig(BoardConfig)` before `Prepare`, then call `GameStart()` after a successful preparation. The default Watermelon Game uses the first eleven fruit entries addressed by zero-based list index. Extra catalog entries are preserved for future rules but are not spawned or merged by the default rules.

The board refuses a configuration until each of the first eleven item entries carries a sprite, since an item is sized from its sprite. `BoardItemsConfig.IsComplete(List<int>)` lists the entries that lack one, and both the error the board logs and the warning `BoardConfig` logs while the asset is edited name their indices. A configuration applied during a game keeps every item at the same place relative to the board, also when its board sprite has another size. Hiding the board hierarchy, for a pause menu or a screen change, keeps every item as it was; only an item that goes back to the pool is reset.

`BoardConfig.BoardSpawnGuideLineSprite` configures the one-segment sprite used for the vertical, tiled spawn guide line. The guide line appears only during a drag, is two fifths of the spawn marker's width, and renders at board sorting order `+1`; the spawn marker is drawn at `+2`.

`BoardConfig.SoundConfig` holds the optional board sounds, but not the volumes they are played at. Every clip can be left empty, and a moment without one stays silent, so a board can be configured with only the sounds a project already has. It carries one clip per `BoardSoundType` (`GameStart`, `GameEnd`, `ItemDrop`), a BGM playlist with shuffle, inter-track interval, and cycle count, and the merge clip list. The playlist starts on `GameStart()` and stops on `GameEnd()`, on `Prepare()`, when the board is given another `AudioManager`, and when it is destroyed. The board stops only its own playlist: music the project has put on since, such as a fever theme through `PlayBgm` or `TransitionBgm`, plays on. An `IAudioManager` that the project implements itself has to define `StopBgmPlaylist(clips)` for that; until it does, the board stops whatever plays there.

Merge sounds follow the combo: the first merge plays the first clip of `ItemMergeClips`, and every merge that lands within `MergeComboInterval` (5 seconds by default) of the one before it steps one clip further, stopping at the last one. A merge that comes later starts the combo over. `BoardController.MergeComboIndex` exposes the current step, and `PlayBoardSound(BoardSoundType)` / `PlayItemMergeSound()` are `protected virtual`.

The combo counts every merge whether or not the configuration carries merge sounds, so `OnMergeComboChanged` reports it on a silent board as well: the first merge reports 0, and `Prepare` reports -1 when it drops a running combo. The step climbs no further than the last entry of `ItemMergeClips`, empty slots included, so it stays at 0 while that list holds one entry or none; a board that shows a longer combo without sounds fills the list with that many empty slots. The end of the combo interval is not reported by itself: the next merge after it starts over at 0, which is reported only when the step was above 0.

Board sounds are played through `Mu3Library.Audio.AudioManager`. `BoardController.AudioManager` accepts the `IAudioManager` a project already runs, which the board then shares without touching its lifetime or its volumes. While none is assigned the board creates one of its own with the first sound it plays, drives it from `Update`, applies `BoardController.BgmVolume` to it, and disposes it with the board.

The volumes are not part of the configuration; the project sets them on the board. `BoardController.SfxVolume` (1 by default) is passed to the audio manager per sound, which scales it with its own SFX and master volume, so it works on a shared manager as well. `BoardController.BgmVolume` (0.8 by default) is only applied to the audio manager the board created for itself, and takes effect right away while that one is playing; an assigned manager keeps the BGM volume the project set on it. Both clamp to 0 to 1.

`BoardItemScoreRule.GetScore(int)` is virtual and defaults to the triangular Watermelon Game score progression, allowing external projects to override scoring.

## Events

`BoardController` reports what happens on it so a project can drive its UI and its effects without polling the board:

| Event | Raised with |
| --- | --- |
| `OnBoardPrepared` / `OnGameStarted` / `OnGameEnded` | Nothing; the session moved on. |
| `OnScoreChanged` | The new score, also when `Prepare` starts the board over or restores a snapshot with another score. |
| `OnScoreAdded` | The points a single change paid out, and the score they were added to. A change that moves nothing, because the score stops at zero, is not reported. |
| `OnNextItemChanged` | `NextItemIndex`, the preview one item ahead. |
| `OnBoardConfigChanged` | The configuration that was applied to the board and to every item on it. |
| `OnHoldingItemChanged` | The item now in the player's hand, null when the hand was emptied. |
| `OnHoldingItemMoved` | Where the held item was moved to, as a fraction of the board area width; `HoldingNormalizedX` reads the same value. |
| `OnItemDropped` | The item the player released, already falling and counted. |
| `OnItemAdded` / `OnItemRemoved` | An item that joined or left the board, whoever put it there. A removed item still carries its catalog entry and its place while the event runs. |
| `OnItemMerged` | A `BoardMergeInfo`: the entry that merged, the entry it became, the item it became, where it happened, and the points it paid. |
| `OnMergeComboChanged` | The merge combo step, also on a board without merge sounds; -1 when the combo is dropped. |
| `OnCommandEnqueued` / `OnCommandFinished` / `OnCommandFailed` | The board command that was taken, finished, or threw. |

```csharp
boardController.OnItemMerged += info =>
{
    if (!info.IsValid)
    {
        return;
    }

    Vector2 localPosition = boardArea.BoardLocalNormalizedPositionToLocal(info.BoardNormalizedPosition);
    ShowScorePopup(localPosition, info.Score);

    if (info.MergedItemIndex < 0)
    {
        ShowLastItemBanner();
    }
};
```

Every merge is reported, the ones the board finds by itself and the ones a command carries out, because both run through `CountMerge(BoardMergeInfo)`. `CountMerge()` still counts a merge that cannot tell what it merged, and reports `BoardMergeInfo.Unknown`.

A handler can call `GameEnd()` or `Prepare()`, as a rule that wins the game on the first watermelon does from `OnItemMerged`. The board then hands out no further item in that frame, and a drag on a board that is not running neither moves nor drops the item in hand. It also advances no further command in that frame, so an ended game keeps the score and the events it ended with: the command that raised the event finishes the step it is in, and the commands after it are not advanced. A merge whose `OnScoreChanged` handler ends the game still puts the merged item on the board and reports `OnItemMerged`, while a second merge found in the same frame neither pays its points nor is reported, and its pair stays on the board. After `GameEnd()` the commands left over stay in `Commands`, are not advanced on the ended board, and are dropped by `Prepare`, which a board that ended needs before its next `GameStart()`; a `Prepare()` from the handler drops them at once. A `SequenceCommand` or `ParallelCommand` stops the same way between the commands it holds: the command in it that raised the event finishes its step, and the group advances no further command in that frame. A group that runs outside a board, through `BoardCommandRunner`, advances every command of its step. A merge during which a handler of an event it raises, such as `OnScoreChanged`, `OnItemRemoved`, `OnItemAdded`, or `OnMergeComboChanged`, calls `Prepare()` skips the rest of its step instead: it puts no merged item on the new board, counts nothing into `MergeCount`, and raises no `OnItemMerged`. `RemoveItemsCommand` and `PromoteItemCommand` stop the same way: they take no further item off the board, pay no points into the new board, and neither complete nor call their callback. A `TryReplaceItem` whose `OnItemRemoved` handler calls `Prepare()` puts no replacement on the new board and returns false, and an `AddScore` whose `OnScoreChanged` handler calls `Prepare()` raises no `OnScoreAdded`, since `Prepare` already reported the score the new board starts with. The board's own steps stop the same way. A release during which an `OnHoldingItemMoved`, `OnHoldingItemChanged`, or `OnItemAdded` handler calls `Prepare()` drops nothing onto the new board, counts nothing into `SpawnCount`, and raises no `OnItemDropped`. Handing out the item in hand stops when an `OnHoldingItemChanged` or `OnNextItemChanged` handler calls it, so the new board keeps the preview `Prepare` drew, a restored one included. A `TrySpawnItem` whose `OnItemAdded` handler calls it returns false and no item, so a `SpawnItemCommand` keeps no `SpawnedItem` and a `TryReplaceItem` returns false as well. A `GameEnd()` whose `OnHoldingItemChanged` handler calls it raises no `OnGameEnded`. A `Prepare` during which a handler of an event it raises calls `Prepare()` again stops there and leaves the board the inner call prepared, with the commands it was given, and that board is reported once, its score included.

## Commands

The board runs its work as commands, and a project can hand it its own. `BoardController.EnqueueCommand(IBoardCommand)` takes a command, `CancelCommand`, `CancelCommands<T>()` and `CancelAllCommands()` stop one, `HasCommand<T>()` and `Commands` report what is queued, and `OnCommandEnqueued`, `OnCommandFinished` and `OnCommandFailed` follow it. Commands are advanced only while the board runs, so one given to a prepared board waits for `GameStart()`, and `Prepare` drops whatever is left.

`IBoardCommand` is the whole contract: `Run()` until it reports `IsRunning` or `IsCompleted`, then `Dispose()`. Add `IUpdatableBoardCommand` to be advanced every frame and `ICancelableBoardCommand` to be stoppable. `BoardCommand` implements all three and hands out the lifecycle hooks instead, so a command only overrides `OnRun`, `OnUpdate`, `OnComplete`, `OnCancel` and `OnDispose`, and closes itself with `Complete()` or `Cancel()`. `IGuardedBoardCommand` is for a command that advances several commands within one step, as the command groups do: the board hands it a guard when it accepts it, and the guard turns false once the board stops running. `CompositeBoardCommand` implements it, so a group derived from it only asks `CanContinueStep()` before each command it advances. `BoardCommandRunner` drives one command through the optional parts of the contract; the board queue and the command groups both run on it, and it can host commands outside a board as well.

`BoardController.CommandContext` is what a command is given to reach the board: `TrySpawnItem`, `TryReplaceItem`, `RemoveItem`, `ContainsItem`, `AddScore`, `CountMerge()`, `CountMerge(BoardMergeInfo)`, `PlayBoardSound`, `PlayItemMergeSound`, `EnqueueCommand`, and the `Area`, `Config`, `ScoreRule`, `Items` and `HoldingItem` it reads. A command written outside this package only takes `IBoardCommandContext`, so it never reaches into the board itself.

The package carries these commands:

| Command | What it does |
| --- | --- |
| `Flow.ActionCommand` | Runs one callback. |
| `Flow.DelayCommand` | Waits for a while. |
| `Flow.WaitUntilCommand` | Waits until the board is in a given state, with an optional timeout that cancels it. |
| `Flow.SequenceCommand` | Runs commands one after another; a step that gives up cancels the sequence. |
| `Flow.ParallelCommand` | Runs commands side by side and finishes with the last one. |
| `Flow.CompositeBoardCommand` | The base the two groups above are built on, for an order this package does not carry. |
| `Item.MergingCommand` | Merges a pair of equal items: both leave, the points are paid, the next entry falls in where they met. |
| `Item.SpawnItemCommand` | Drops an item onto the board without the player holding it. |
| `Item.RemoveItemsCommand` | Takes items off the board, optionally paying out their merge score. |
| `Item.PromoteItemCommand` | Grows a single item into a later catalog entry where it stands. |
| `Item.ShakeBoardCommand` | Pushes every item around for a while, measured against the board height. |
| `Score.AddScoreCommand` | Pays points into the board score, negative for a penalty. |

`MergingCommand` is the one merge of this package. The board builds one for every touching pair it finds, and a project builds one for a pair it picked itself, a magnet power-up pulling together two items that never touched — touching is only the board's own condition, the command asks for nothing but the same catalog index. It reserves the pair while it waits its turn, so nothing else can claim it. `GetMergedIndex`, `GetMergeScore`, `SpawnMergedItem`, `TryGetMergedPosition` and `PlayMergeSound` are `protected virtual`, and `BoardController.CreateMergingCommand(BoardItem, BoardItem)` is the factory to override so the whole board runs a subclass.

A scripted board moment is those pieces put together:

```csharp
IBoardCommandContext context = boardController.CommandContext;

boardController.EnqueueCommand(new SequenceCommand(
    new SpawnItemCommand(context, 0, new Vector2(0.5f, 0.95f)),
    new DelayCommand(0.5f),
    new ShakeBoardCommand(context, 0.4f),
    new AddScoreCommand(context, 100)));
```

A project's own command derives from `BoardCommand` and reaches the board through the context:

```csharp
public class ClearRowCommand : BoardCommand
{
    private readonly IBoardCommandContext _context;
    private readonly float _normalizedY;

    public ClearRowCommand(IBoardCommandContext context, float normalizedY)
    {
        _context = context;
        _normalizedY = normalizedY;
    }

    protected override void OnRun()
    {
        List<BoardItem> items = new();
        foreach (var item in _context.Items)
        {
            if (item != null &&
                _context.Area.TryLocalToBoardLocalNormalizedPosition(item.transform.localPosition, out Vector2 position) &&
                Mathf.Abs(position.y - _normalizedY) < 0.05f)
            {
                items.Add(item);
            }
        }

        _context.EnqueueCommand(new RemoveItemsCommand(_context, items, true));

        Complete();
    }
}
```

`BoardArea` also calculates aspect-preserving local, screen, and world rectangles, mathematical screen-to-board-plane conversions, boundary-aware area checks, and position clamping helpers.

Runtime configuration changes validate the complete default catalog before updating the board, active items, and the held item together. Pool reuse resets item presentation and physics state before the next item is initialized.

## Input

`BoardArea` takes its touches from the `InputHandler` on the same GameObject, which it adds itself when there is none, also on a board created in code with `AddComponent<BoardArea>()`. The handler turns the mouse and the touches into one drag at a time: a press inside the board takes the held item along, and the release drops it there.

The handler reads the input backend that **Active Input Handling** (Project Settings > Player) enables:

| Active Input Handling | Input System package | `InputHandler` reads |
| --- | --- | --- |
| Input Manager (Old) | Not needed | `UnityEngine.Input` |
| Input System Package (New) | Required | `Mouse.current` and the touches of the EnhancedTouch API |
| Both | Installed | The Input System, as under "Input System Package (New)" |
| Both | Not installed | `UnityEngine.Input` |

The package does not depend on the Input System. Its assembly defines `MU3LIBRARY_INPUTSYSTEM_SUPPORT` while `com.unity.inputsystem` is installed, and the handler reads the Input System while that symbol and Unity's `ENABLE_INPUT_SYSTEM` are both defined. While it reads the touches it holds one `EnhancedTouchSupport.Enable()` call, and while it reads the mouse it listens to `InputSystem.onDeviceChange`; `OnDisable` gives both back. Under "Input System Package (New)" without the package there is nothing it can read, and it logs a warning once.

A drag that is taken away before it is released is canceled, not dropped: the `InputHandler` is disabled, the application loses focus or is paused, the touch it follows vanishes or is canceled by the system, the mouse is disconnected, or the Input System resets the mouse. `InputHandler.OnTouchCanceled`, `BoardArea.OnTouchCanceled`, and `BoardController.OnDragCancel(Vector2)` report it in place of `OnTouchEnded` and `OnDragEnd`, with the screen position the `InputHandler` last reported for the drag, which can lie outside the board since moves outside it are not forwarded to the board. The held item stays in hand where the drag last put it, and nothing is dropped or counted, so a project can switch the input off for a popup, an ad, or the back button while the player holds the item. A listener that follows a drag through `OnTouchEnded` also listens to `OnTouchCanceled`.

Anything that takes the focus from the application or pauses it, such as switching to another window or sending it to the background, therefore leaves the held item in hand. The input backends let go of a held button by themselves once the focus is gone: in a Windows player the Input Manager reports it released in the first frame without the focus, and under the default **Background Behavior** (`InputSettings.backgroundBehavior`) the Input System resets the mouse, which releases its buttons, when the focus leaves a player that runs in the background, and resets or syncs it when the focus comes back to one that does not. `InputHandler` takes none of this for a release. It cancels the drag on `OnApplicationFocus(false)` and `OnApplicationPause(true)`, which reached the handler before the backend reported the button released in the Editor and in a Windows player, and under the Input System also on a reset of the mouse it reads, so the drag ends as canceled even without the focus message. Moving the focus from the Editor's Game view to another Editor window sends `OnApplicationFocus(false)` as well. The reset also cancels the touches of the touch screen, which ends a touch drag as canceled by the system. `OnApplicationFocus(bool)` and `OnApplicationPause(bool)` are `protected virtual`, so a subclass that declares its own overrides them and calls the base method.

A press that lands on UI does not start a drag. The handler raycasts the press position through the current `EventSystem`, which reaches uGUI canvases and UI Toolkit panels; it reaches a UI Toolkit panel only while that `EventSystem` has an input module and keeps its UI Toolkit integration on, as it does by default. A hit of a `PhysicsRaycaster` or `Physics2DRaycaster` is a scene object, such as a board item, and does not count, and without an `EventSystem` no press is held back. A press that was held back stays no drag until it is released, also when it moves onto the board. Turn **Ignore Press Over UI** off on the `InputHandler`, or set `IgnorePressOverUI` to false, to let such presses through. A full-screen raycast target over the board holds back every press, so leave **Raycast Target** off on a graphic that only decorates the board.

`InputHandler.DragStartFilter` holds a press back by the project's own rule. It is asked with the screen position of every mouse press and touch before it starts a drag, and every function added has to return true:

```csharp
InputHandler inputHandler = boardArea.GetComponent<InputHandler>();
inputHandler.DragStartFilter += screenPosition => !pauseMenu.IsOpen;
```

A subclass can override `CanStartDrag(Vector2)` and `IsPointerOverUI(Vector2)`, and drive the handler from another input source by overriding `IsMousePresent`, `MousePosition`, `GetMouseButtonDown()`, `GetMouseButton()`, `TouchCount`, and `GetTouch(int)` together. `BoardArea` uses a subclass that is already on its GameObject instead of adding an `InputHandler`.

## Install

The package depends on Base, so install the two packages in the order Base, Watermelon Game. In Unity, open **Window > Package Manager**, choose **+ > Add package from git URL...**, and enter each URL in that order, with each placeholder replaced by that package's own release version:

```text
https://github.com/doqltl179/Mu3Library_ForUnity.git?path=packages/base#base/v<base-version>
https://github.com/doqltl179/Mu3Library_ForUnity.git?path=packages/game/watermelon#game/watermelon/v<watermelon-version>
```

The Installation section of the [repository README](https://github.com/doqltl179/Mu3Library_ForUnity) gives these URLs with the latest release tags, and the `dependencies` of this package's `package.json` name the lowest Base version it works with.

Inside this repository, the project config `tools/unity-projects/watermelon` names the package as `"checkout"` instead, and the repository's tools write the absolute path of the package folder into each Unity project they generate from it, which works only for that checkout.
