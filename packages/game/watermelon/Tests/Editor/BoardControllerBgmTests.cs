using System;
using Mu3Library.Audio;
using Mu3Library.Game.WatermelonGame.Board.Config;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mu3Library.Game.WatermelonGame.Tests
{
    /// <summary>
    /// The board BGM on an audio manager the project shares with the board.
    /// </summary>
    public class BoardControllerBgmTests
    {
        /// <summary>
        /// The moments at which the board stops its BGM.
        /// </summary>
        public enum BoardStop
        {
            GameEnd,
            Prepare,
            SceneUnload,
        }

        /// <summary>
        /// The ways a project puts on music of its own while the board plays.
        /// </summary>
        public enum ProjectMusic
        {
            PlayBgm,
            TransitionBgm,
            PlayBgmPlaylist,
        }

        private TestBoard _board;
        private AudioManager _audioManager;

        private AudioClip _boardClip;
        private AudioClip _projectClip;

        [SetUp]
        public void SetUp()
        {
            _board = new TestBoard();
            _audioManager = new AudioManager();

            _boardClip = AudioClip.Create("Board", 8000, 1, 8000, false);
            _projectClip = AudioClip.Create("Project", 8000, 1, 8000, false);
        }

        [TearDown]
        public void TearDown()
        {
            _board.Dispose();

            // The manager root goes first: Dispose destroys it with Object.Destroy, which edit mode refuses.
            GameObject audioRoot = GameObject.Find("AudioManagerRoot");
            if (audioRoot != null)
            {
                Object.DestroyImmediate(audioRoot);
            }

            _audioManager.Dispose();

            Object.DestroyImmediate(_boardClip);
            Object.DestroyImmediate(_projectClip);
        }

        [Test]
        public void BoardStop_BoardBgmPlays_StopsIt([Values] BoardStop stop)
        {
            StartGameWithBgm(_board);

            StopBoard(stop);

            Assert.IsFalse(IsPlaying(_boardClip), "The board BGM stopped.");
        }

        [Test]
        public void BoardStop_ProjectPutOnItsOwnMusic_LeavesItPlaying([Values] BoardStop stop, [Values] ProjectMusic music)
        {
            StartGameWithBgm(_board);

            switch (music)
            {
                case ProjectMusic.PlayBgm: _audioManager.PlayBgm(_projectClip); break;
                case ProjectMusic.TransitionBgm: _audioManager.TransitionBgm(_projectClip); break;
                case ProjectMusic.PlayBgmPlaylist: _audioManager.PlayBgmPlaylist(new[] { _projectClip }); break;
            }

            Assert.IsTrue(IsPlaying(_projectClip), "The project music started.");

            StopBoard(stop);

            Assert.IsTrue(IsPlaying(_projectClip), "The project music plays on.");
        }

        /// <summary>
        /// A game scene that is loaded again before the old one is unloaded, both boards on one configuration.
        /// </summary>
        [Test]
        public void SceneUnload_NextBoardOfTheSameConfigPlays_LeavesItsBgmPlaying()
        {
            BoardConfig config = StartGameWithBgm(_board);

            using TestBoard nextBoard = new TestBoard();
            nextBoard.Board.AudioManager = _audioManager;
            nextBoard.Board.SetBoardConfig(config);
            nextBoard.Board.Prepare();
            nextBoard.Board.GameStart();

            StopBoard(BoardStop.SceneUnload);

            Assert.IsTrue(IsPlaying(_boardClip), "The BGM of the next board plays on.");
        }

        private BoardConfig StartGameWithBgm(TestBoard board)
        {
            board.Board.AudioManager = _audioManager;

            BoardConfig config = board.Prepare();
            SerializedObject serializedConfig = new SerializedObject(config);
            SerializedProperty bgmClips = serializedConfig.FindProperty("_soundConfig._bgmClips");
            bgmClips.arraySize = 1;
            bgmClips.GetArrayElementAtIndex(0).objectReferenceValue = _boardClip;
            serializedConfig.ApplyModifiedPropertiesWithoutUndo();

            board.Board.GameStart();
            Assert.IsTrue(IsPlaying(_boardClip), "The board BGM started.");

            return config;
        }

        private void StopBoard(BoardStop stop)
        {
            switch (stop)
            {
                case BoardStop.GameEnd: _board.Board.GameEnd(); break;
                case BoardStop.Prepare: _board.Board.Prepare(); break;
                case BoardStop.SceneUnload: TestBoard.SendOnDestroy(_board.Board); break;
                default: throw new ArgumentOutOfRangeException(nameof(stop), stop, null);
            }
        }

        private static bool IsPlaying(AudioClip clip)
        {
            foreach (BgmController controller in GameObject.Find("AudioManagerRoot").GetComponentsInChildren<BgmController>())
            {
                if (controller.IsPlaying && controller.IsSameClip(clip))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
