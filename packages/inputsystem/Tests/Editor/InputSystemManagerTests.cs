using System.Text.RegularExpressions;
using Mu3Library.IS;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Mu3Library.Tests
{
    public class InputSystemManagerTests
    {
        private const string AssetId = "Test";

        private InputSystemManager _manager;
        private InputActionAsset _asset;
        private InputAction _jump;
        private InputAction _move;
        private Keyboard _keyboard;
        private Gamepad _gamepad;

        [SetUp]
        public void SetUp()
        {
            _manager = new InputSystemManager();

            // An asset from outside the manager, so Dispose never destroys it and the test owns it.
            _asset = ScriptableObject.CreateInstance<InputActionAsset>();
            InputActionMap map = _asset.AddActionMap("Player");
            _jump = map.AddAction("Jump", binding: "<Keyboard>/space");
            _move = map.AddAction("Move");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
        }

        [TearDown]
        public void TearDown()
        {
            _manager.Dispose();

            _asset.Disable();
            Object.DestroyImmediate(_asset);

            InputSystem.RemoveDevice(_keyboard);
            InputSystem.RemoveDevice(_gamepad);
        }

        [Test]
        public void StartInteractiveRebind_CanceledOnADisabledAsset_LeavesTheActionDisabled()
        {
            _manager.AddInputActionAsset(_asset, AssetId, enable: false);

            InputActionRebindingExtensions.RebindingOperation rebind = _manager.StartInteractiveRebind(_jump, 0);
            Assert.IsNotNull(rebind);
            rebind.Cancel();

            Assert.IsFalse(_jump.enabled, "A rebind gives the action back the state it had.");
        }

        [Test]
        public void StartInteractiveRebind_CompletedOnADisabledAsset_LeavesTheActionDisabled()
        {
            _manager.AddInputActionAsset(_asset, AssetId, enable: false);
            bool completed = false;

            InputActionRebindingExtensions.RebindingOperation rebind = _manager.StartInteractiveRebind(_jump, 0, onComplete: () => completed = true);
            Assert.IsNotNull(rebind);
            rebind.Complete();

            Assert.IsTrue(completed);
            Assert.IsFalse(_jump.enabled, "A rebind gives the action back the state it had.");
        }

        [Test]
        public void StartInteractiveRebind_EndedOnAnEnabledAsset_EnablesTheActionAgain()
        {
            _manager.AddInputActionAsset(_asset, AssetId, enable: true);

            InputActionRebindingExtensions.RebindingOperation rebind = _manager.StartInteractiveRebind(_jump, 0);
            Assert.IsNotNull(rebind);
            Assert.IsFalse(_jump.enabled, "The action is off while it is rebound.");
            rebind.Cancel();

            Assert.IsTrue(_jump.enabled);
        }

        [Test]
        public void StartInteractiveRebind_CompositeHeadIndex_IsRejectedWithoutTouchingTheAction()
        {
            _manager.AddInputActionAsset(_asset, AssetId, enable: true);
            bool started = false;
            _manager.OnRebindStarted += (_, _) => started = true;

            LogAssert.Expect(LogType.Error, new Regex("composite"));
            InputActionRebindingExtensions.RebindingOperation rebind = _manager.StartInteractiveRebind(_move, 0);

            Assert.IsNull(rebind);
            Assert.IsFalse(started);
            Assert.IsTrue(_move.enabled, "A rejected rebind leaves the action as it was.");
        }

        [Test]
        public void StartInteractiveRebind_CompositePartIndex_StartsTheRebind()
        {
            _manager.AddInputActionAsset(_asset, AssetId, enable: true);

            InputActionRebindingExtensions.RebindingOperation rebind = _manager.StartInteractiveRebind(_move, 1);
            Assert.IsNotNull(rebind);
            rebind.Cancel();

            Assert.IsTrue(_move.enabled);
        }

        [Test]
        public void StartInteractiveRebind_IsCanceledByEveryControlGivenForIt(
            [Values] bool byKeyboard, [Values] bool byTheFirst, [Values] bool forKeyboardOnly)
        {
            _manager.AddInputActionAsset(_asset, AssetId, enable: true);
            InputControl pressed = byKeyboard ? _keyboard.escapeKey : _gamepad.startButton;
            InputControl other = byKeyboard ? _gamepad.startButton : _keyboard.escapeKey;
            int canceled = 0;

            _manager.StartInteractiveRebind(
                _jump,
                0,
                targetDeviceTypes: forKeyboardOnly ? new[] { typeof(Keyboard) } : null,
                cancellingThroughControls: byTheFirst ? new[] { pressed, other } : new[] { other, pressed },
                onCancel: () => canceled++);
            if (byKeyboard)
            {
                Press(Key.Escape);
            }
            else
            {
                InputSystem.QueueStateEvent(_gamepad, new GamepadState(GamepadButton.Start));
                InputSystem.Update();
            }

            Assert.AreEqual(1, canceled);
            Assert.IsNull(_jump.bindings[0].overridePath, "The control that canceled is not bound.");
            Assert.IsTrue(_jump.enabled);
        }

        [Test]
        public void StartInteractiveRebind_WithSeveralCancelControls_BindsAnotherKey()
        {
            _manager.AddInputActionAsset(_asset, AssetId, enable: true);
            int canceled = 0;

            InputActionRebindingExtensions.RebindingOperation rebind = _manager.StartInteractiveRebind(
                _jump,
                0,
                cancellingThroughControls: new InputControl[] { _keyboard.escapeKey, _gamepad.startButton },
                onCancel: () => canceled++);
            Press(Key.J);
            rebind.Complete();
            bool handled = Press(Key.Escape);

            Assert.AreEqual("<Keyboard>/j", _jump.bindings[0].overridePath);
            Assert.Zero(canceled, "The rebind was over before the cancel control was pressed.");
            Assert.IsFalse(handled, "The press is left to the game's actions again.");
        }

        [Test]
        public void StartInteractiveRebind_DisposedWhileItRuns_LeavesTheCancelControlsAlone()
        {
            _manager.AddInputActionAsset(_asset, AssetId, enable: true);
            int canceled = 0;

            InputActionRebindingExtensions.RebindingOperation rebind = _manager.StartInteractiveRebind(
                _jump,
                0,
                cancellingThroughControls: new InputControl[] { _keyboard.escapeKey, _gamepad.startButton },
                onCancel: () => canceled++);
            rebind.Dispose();
            bool handled = Press(Key.Escape);

            Assert.Zero(canceled);
            Assert.IsFalse(handled, "The press is left to the game's actions again.");
        }

        [Test]
        public void Dispose_DisablesAnAssetFromOutsideAndKeepsIt()
        {
            _manager.AddInputActionAsset(_asset, AssetId, enable: true);
            Assert.IsTrue(_asset.enabled);

            _manager.Dispose();

            Assert.IsFalse(_asset.enabled, "An asset leaving the manager stops firing, as one replaced under its id does.");
            Assert.IsTrue(_asset != null, "An asset from outside belongs to its caller and is not destroyed.");
        }

        /// <summary>
        /// Presses the key and returns whether a listener marked the press as handled, which keeps it from actions.
        /// </summary>
        private bool Press(Key key)
        {
            bool handled = false;
            System.Action<InputEventPtr, InputDevice> record = (eventPtr, device) => handled |= eventPtr.handled;
            InputSystem.onEvent += record;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            InputSystem.Update();
            InputSystem.onEvent -= record;
            return handled;
        }
    }
}
