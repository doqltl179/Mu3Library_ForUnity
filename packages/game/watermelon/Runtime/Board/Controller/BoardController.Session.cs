using Mu3Library.Game.WatermelonGame.Board.Config;
using Mu3Library.Game.WatermelonGame.Board.Item;
using UnityEngine;

namespace Mu3Library.Game.WatermelonGame.Board
{
    public partial class BoardController
    {
        private enum SessionState
        {
            Unprepared,
            Prepared,
            Running,
            Ended,
        }

        protected bool _isPrepared;
        public bool IsPrepared => _isPrepared;

        protected bool _isRunning;
        public bool IsRunning => _isRunning;

        protected bool _isEnded;
        public bool IsEnded => _isEnded;

        protected int _score;
        public int Score => _score;

        protected int _spawnCount;
        public int SpawnCount => _spawnCount;

        protected int _mergeCount;
        public int MergeCount => _mergeCount;

        /// <summary>
        /// The score <see cref="OnScoreChanged"/> last reported. Prepare reports its score when it
        /// <br/> differs from this one, so a Prepare that a handler runs inside another, after the
        /// <br/> outer one already reset the score, still tells the listeners where the score went.
        /// </summary>
        private int _lastReportedScore;

        /// <summary>
        /// How many times the board was prepared, a refused Prepare not counted. A call that
        /// <br/> raises an event reads it before and after, which tells it whether a handler prepared
        /// <br/> the board again before the call went on.
        /// </summary>
        private int _preparationCount;

        /// <summary>
        /// True when the board was prepared again after a call read <paramref name="preparationCount"/>
        /// <br/> from <see cref="_preparationCount"/>. The new board was already set up and reported by
        /// <br/> then, so the call leaves the rest of its work undone.
        /// </summary>
        private bool WasPreparedSince(int preparationCount)
            => preparationCount != _preparationCount;

        #region Utility
        /// <summary>
        /// Adds to the board score and reports it through <see cref="OnScoreChanged"/> and
        /// <see cref="OnScoreAdded"/>.
        /// <br/> Merges count themselves through here, and so does a command that awards points,
        /// <br/> which keeps every score change on one path.
        /// <br/> A negative amount takes points away but never pushes the score below zero.
        /// </summary>
        public virtual void AddScore(int amount)
        {
            if (amount == 0)
            {
                return;
            }

            int previousScore = _score;
            _score = Mathf.Max(0, _score + amount);

            int preparationCount = _preparationCount;

            _lastReportedScore = _score;
            OnScoreChanged?.Invoke(_score);

            // A handler that prepared the board again already reported the score the new board
            // starts with, and the points paid here belong to the board before it.
            if (WasPreparedSince(preparationCount))
            {
                return;
            }

            // The score stops at zero, so what was really paid out can be less than what the
            // amount asked for, and a change that moved nothing is worth no popup.
            int addedScore = _score - previousScore;
            if (addedScore != 0)
            {
                OnScoreAdded?.Invoke(addedScore, _score);
            }
        }

        /// <summary>
        /// Counts one merge without telling what it merged, which reports
        /// <see cref="BoardMergeInfo.Unknown"/> through <see cref="OnItemMerged"/>.
        /// <br/> Prefer <see cref="CountMerge(BoardMergeInfo)"/>, which is what the board's own
        /// <br/> merges use, so a project listening for merges learns what happened.
        /// </summary>
        public virtual void CountMerge()
            => CountMerge(BoardMergeInfo.Unknown);

        /// <summary>
        /// Counts one merge and reports it through <see cref="OnItemMerged"/>. Every merge runs
        /// <br/> through here, the ones the board found by itself and the ones a command carried out.
        /// </summary>
        public virtual void CountMerge(BoardMergeInfo mergeInfo)
        {
            _mergeCount++;

            OnItemMerged?.Invoke(mergeInfo);
        }

        public virtual void GameStart()
        {
            if (CurrentSessionState != SessionState.Prepared)
            {
                Debug.LogWarning("Board can only start from the prepared state.", this);
                return;
            }

            SetSessionState(SessionState.Running);

            Debug.Log("Game Started");

            PlayBoardSound(BoardSoundType.GameStart);
            StartBoardBgm();

            OnGameStarted?.Invoke();
        }

        public virtual void GameEnd()
        {
            if (CurrentSessionState == SessionState.Unprepared || CurrentSessionState == SessionState.Ended)
            {
                return;
            }

            SetSessionState(SessionState.Ended);

            int preparationCount = _preparationCount;

            // The player can still be holding an item when the board overflows.
            ReleaseHoldingItem();

            // A handler of the emptied hand that prepared the board again started over, and the
            // new board is not told that the old game ended.
            if (WasPreparedSince(preparationCount))
            {
                return;
            }

            Debug.Log("Game Ended");
            Debug.Log($"Score: {_score}");

            // The playlist stops first, so the sound that closes the game is not buried under it.
            StopBoardBgm();
            PlayBoardSound(BoardSoundType.GameEnd);

            OnGameEnded?.Invoke();
        }

        public virtual void Prepare(BoardSnapshot snapshot = null)
        {
            if (!CanPrepare())
            {
                return;
            }

            int preparationCount = ++_preparationCount;

            _score = 0;
            _spawnCount = 0;
            _mergeCount = 0;
            _lastDropTime = float.NegativeInfinity;
            _holdingNormalizedX = 0.5f;

            SetSessionState(SessionState.Unprepared);

            StopBoardBgm();
            ResetMergeCombo();

            // Each step from here on can raise an event, and a handler that prepares the board
            // again runs a whole Prepare of its own. That one is the board the game goes on with,
            // so this call stops instead of clearing it, restoring over it, or reporting it twice.
            if (WasPreparedSince(preparationCount))
            {
                return;
            }

            _restoredItemIndices.Clear();

            ClearAllCommands();

            if (WasPreparedSince(preparationCount))
            {
                return;
            }

            ReleaseHoldingItem();

            if (WasPreparedSince(preparationCount))
            {
                return;
            }

            PoolItemAll();

            if (WasPreparedSince(preparationCount))
            {
                return;
            }

            // The screen can have changed since the board was fitted.
            _boardArea.FitOrCalculateBounds();

            if (snapshot != null)
            {
                RestoreSnapshot(snapshot);

                if (WasPreparedSince(preparationCount))
                {
                    return;
                }
            }

            // The preview runs one item ahead, so the first one is drawn before the game starts.
            // A restored board hands out the items it was saved with first, so the draws they
            // already took are counted here.
            _drawCount = _spawnCount + _restoredItemIndices.Count;
            SetNextItemIndex(DrawNextItemIndex());

            if (WasPreparedSince(preparationCount))
            {
                return;
            }

            Debug.Log("Game Prepared");

            SetSessionState(SessionState.Prepared);

            // The score was set here and not through AddScore, so a score label is told once about
            // the score the board starts over with or the one the snapshot brought back. It is
            // told once the board is prepared, so the handler reads the board it will play on.
            if (_score != _lastReportedScore)
            {
                _lastReportedScore = _score;
                OnScoreChanged?.Invoke(_score);

                if (WasPreparedSince(preparationCount))
                {
                    return;
                }
            }

            OnBoardPrepared?.Invoke();
        }

        private void SetSessionState(SessionState state)
        {
            _isPrepared = state != SessionState.Unprepared;
            _isRunning = state == SessionState.Running;
            _isEnded = state == SessionState.Ended;
        }

        private SessionState CurrentSessionState =>
            _isEnded
                ? SessionState.Ended
                : _isRunning
                    ? SessionState.Running
                    : _isPrepared
                        ? SessionState.Prepared
                        : SessionState.Unprepared;

        private bool CanPrepare()
        {
            if (_boardArea == null)
            {
                Debug.LogError("Board cannot be prepared without a BoardArea.", this);
                return false;
            }

            if (_itemResource == null)
            {
                Debug.LogError("Board cannot be prepared without a board item resource.", this);
                return false;
            }

            return IsCompleteBoardConfig(_boardConfig);
        }

        protected bool CheckGameEnd()
        {
            if (_boardArea == null)
            {
                return false;
            }

            Rect boardRect = _boardArea.LocalRect;
            if (boardRect.width <= Mathf.Epsilon || boardRect.height <= Mathf.Epsilon)
            {
                return false;
            }

            // An item that is stacked above the top edge of the board area has left the board.
            // The displayed item-out line is only a guide and never decides the game end.
            float itemOutPosY = boardRect.yMax;

            // Items resting on the floor or on other items are stacked, the side walls do not count.
            foreach (var item in _createdItems)
            {
                if (item == null || item == _holdingItem)
                {
                    continue;
                }

                if (item.IsStackedOverLine(itemOutPosY))
                {
                    return true;
                }
            }

            return false;
        }
        #endregion
    }
}
