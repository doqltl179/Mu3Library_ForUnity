using Mu3Library.Game.WatermelonGame.Board.Config;
using NUnit.Framework;
using UnityEngine;

namespace Mu3Library.Game.WatermelonGame.Tests
{
    /// <summary>
    /// The board picture, which Fit places, against the walls and the touch area, which the board
    /// <br/> rectangle gives.
    /// </summary>
    public class BoardAreaFitTests
    {
        private const float Tolerance = 0.001f;

        private TestBoard _board;

        [SetUp]
        public void SetUp()
        {
            _board = new TestBoard();
        }

        [TearDown]
        public void TearDown()
        {
            _board?.Dispose();
            _board = null;
        }

        // The board is 1 by 2, so the first screen leaves it room to the sides and the second above
        // and below, and each axis of the pivot moves it on one of them.
        [Test]
        public void Prepare_AnyPivot_PictureCoversTheBoardRectangle(
            [Values(0.0f, 0.5f, 1.0f)] float pivotX,
            [Values(0.0f, 0.5f, 1.0f)] float pivotY,
            [Values(1080, 600)] int screenWidth)
        {
            _board.ResizeScreen(screenWidth, 1920);
            _board.Area.Pivot = new Vector2(pivotX, pivotY);

            _board.Prepare();

            AssertPictureCoversTheBoardRectangle();
        }

        [Test]
        public void Prepare_PerspectiveCameraAndPivot_PictureCoversTheBoardRectangle()
        {
            _board.Camera.orthographic = false;
            _board.Area.Pivot = new Vector2(1.0f, 0.5f);

            _board.Prepare();

            AssertPictureCoversTheBoardRectangle();
        }

        [Test]
        public void Prepare_AfterTheScreenChanged_PictureAndBoardRectangleFollowIt()
        {
            _board.Prepare();
            Assert.AreEqual(8.0f, _board.Area.WorldSize.x, Tolerance);

            _board.ResizeScreen(600, 1920);
            _board.Board.Prepare();

            // 600 of 1920 pixels are 6.25 of the 20 units the camera shows, less a tenth on each side.
            Assert.AreEqual(5.0f, _board.Area.WorldSize.x, Tolerance);
            AssertPictureCoversTheBoardRectangle();
        }

        [Test]
        public void OnEnable_AfterTheScreenChanged_PictureAndBoardRectangleFollowIt()
        {
            _board.Prepare();

            _board.ResizeScreen(600, 1920);
            TestBoard.SendOnEnable(_board.Area);

            Assert.AreEqual(5.0f, _board.Area.WorldSize.x, Tolerance);
            AssertPictureCoversTheBoardRectangle();
        }

        [Test]
        public void Prepare_DefaultPivotOnTheSameScreen_LeavesTheBoardInPlace()
        {
            BoardConfig config = _board.CreateConfig(_board.SmallBoardSprite);
            _board.Board.SetBoardConfig(config);

            Transform area = _board.Area.transform;
            Vector3 position = area.position;
            Vector3 scale = area.localScale;
            Rect boardRect = _board.Area.LocalRect;

            _board.Board.Prepare();

            Assert.AreEqual(0.0f, Vector3.Distance(Vector3.zero, area.position), Tolerance);
            Assert.AreEqual(0.0f, Vector3.Distance(position, area.position), Tolerance);
            Assert.AreEqual(0.0f, Vector3.Distance(scale, area.localScale), Tolerance);
            Assert.AreEqual(0.0f, Vector2.Distance(boardRect.min, _board.Area.LocalRect.min), Tolerance);
            Assert.AreEqual(0.0f, Vector2.Distance(boardRect.max, _board.Area.LocalRect.max), Tolerance);
        }

        private void AssertPictureCoversTheBoardRectangle()
        {
            Bounds picture = _board.Area.GetComponent<SpriteRenderer>().bounds;
            string message = $"The picture is at {picture.min} to {picture.max}, the walls at {_board.Area.WorldLB} to {_board.Area.WorldRT}.";

            Assert.Greater(_board.Area.WorldSize.x, 0.0f, "The board has no rectangle.");
            Assert.AreEqual(0.0f, Vector2.Distance(picture.min, _board.Area.WorldLB), Tolerance, message);
            Assert.AreEqual(0.0f, Vector2.Distance(picture.max, _board.Area.WorldRT), Tolerance, message);
        }
    }
}
