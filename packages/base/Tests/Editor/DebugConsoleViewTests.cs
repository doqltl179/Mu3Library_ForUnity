using System;
using System.Reflection;
using Mu3Library.DebugConsole;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mu3Library.Tests
{
    /// <summary>
    /// The scroll position of <see cref="DebugConsoleView"/> on a console that holds
    /// <see cref="DebugConsoleManager.MaxLines"/> lines, drawn in a window, since edit mode does not call OnGUI.
    /// </summary>
    public class DebugConsoleViewTests
    {
        private const int MaxLines = 50;
        // Taller than the line it pushes out, so the end of the lines moves down.
        private const string TallLine = "new\nnew\nnew\nnew";

        private DebugConsoleManager _console;
        private DebugConsoleView _view;
        private InspectorHostWindow _window;
        private IMGUIContainer _container;



        [SetUp]
        public void SetUp()
        {
            _console = new DebugConsoleManager(captureUnityLog: false, isDevelopmentBuild: true) { MaxLines = MaxLines };
            _console.Open();
            _view = DebugConsoleView.Create(_console, dontDestroyOnLoad: false);

            MethodInfo onGUI = typeof(DebugConsoleView).GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(onGUI, "DebugConsoleView declares OnGUI.");
            _container = new IMGUIContainer((Action)onGUI.CreateDelegate(typeof(Action), _view)) { focusable = true };
            _container.style.flexGrow = 1f;
            _window = ScriptableObject.CreateInstance<InspectorHostWindow>();
            _window.rootVisualElement.Add(_container);
            _window.Show();
            _window.position = new Rect(100f, 100f, 600f, 500f);

            for (int i = 0; i < MaxLines; i++)
            {
                _console.Print($"line {i}");
            }

            Draw();
            Assert.That(Scroll, Is.GreaterThan(0f), "The lines are longer than the view.");
        }

        [TearDown]
        public void TearDown()
        {
            _window.Close();
            Object.DestroyImmediate(_view.gameObject);
            _console.Dispose();
        }

        private static FieldInfo ScrollField => typeof(DebugConsoleView).GetField("_scroll", BindingFlags.Instance | BindingFlags.NonPublic);

        private float Scroll => ((Vector2)ScrollField.GetValue(_view)).y;

        private void DrawFrame() => _window.SendEvent(new Event { type = EventType.Repaint });

        // Two frames, since the view scrolls to the end after it drew the new lines.
        private void Draw()
        {
            DrawFrame();
            DrawFrame();
        }

        private void TurnWheelUp() => _window.SendEvent(new Event
        {
            type = EventType.ScrollWheel,
            delta = new Vector2(0f, -5f),
            mousePosition = new Vector2(200f, 150f),
        });

        private void Press(KeyCode key) => _window.SendEvent(new Event { type = EventType.KeyDown, keyCode = key });

        private float GetEnd()
        {
            float scroll = Scroll;
            ScrollField.SetValue(_view, new Vector2(0f, float.MaxValue));
            Draw();
            float end = Scroll;
            ScrollField.SetValue(_view, new Vector2(0f, scroll));
            return end;
        }

        [Test]
        public void NewLineInAFullConsole_IsFollowed_FromTheEnd()
        {
            float before = Scroll;

            _console.Print(TallLine);
            Draw();

            Assert.That(Scroll, Is.GreaterThan(before));
            Assert.That(Scroll, Is.EqualTo(GetEnd()));
        }

        [Test]
        public void NewLineInAFullConsole_LeavesAViewScrolledUp()
        {
            TurnWheelUp();
            _console.Print(TallLine);
            Draw();
            float scrolledUp = Scroll;

            _console.Print(TallLine);
            Draw();

            Assert.That(Scroll, Is.EqualTo(scrolledUp));
            Assert.That(Scroll, Is.LessThan(GetEnd()));
        }

        [Test]
        public void WheelInAFullConsole_LeavesTheEnd_WhileEveryFrameAddsALine()
        {
            for (int i = 0; i < 3; i++)
            {
                _console.Print($"frame {i}");
                DrawFrame();
                TurnWheelUp();
            }

            Draw();

            Assert.That(Scroll, Is.LessThan(GetEnd()));
        }

        [Test]
        public void CommandInAFullConsole_ShowsItsResult_FromAViewScrolledUp()
        {
            int runs = 0;
            _console.OnExecuted += (_, _) => runs++;
            _console.Execute("help");
            TurnWheelUp();
            Draw();
            Assert.That(Scroll, Is.LessThan(GetEnd()));

            _container.Focus();
            Press(KeyCode.UpArrow);
            Press(KeyCode.Return);
            Draw();

            Assert.That(runs, Is.EqualTo(2), "Up and Enter ran the line again.");
            Assert.That(Scroll, Is.EqualTo(GetEnd()));
        }
    }
}
