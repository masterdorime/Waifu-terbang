using UnityEngine;
using UnityEngine.InputSystem;

namespace Sora.UI
{
    public enum MenuCommand
    {
        None,
        Up,
        Down,
        Left,
        Right,
        Confirm,
        Back
    }

    /// <summary>
    /// Keyboard + gamepad menu input. Mouse is optional and is polled, never required.
    /// Holds repeat state so arrowing down a list feels like a menu, not a key-repeat test.
    /// </summary>
    public class MenuInput
    {
        const float FirstRepeat = 0.34f;
        const float RepeatEvery = 0.11f;

        MenuCommand _held;
        float _repeatTimer;

        public bool MouseMoved { get; private set; }
        public bool MousePressed { get; private set; }
        public Vector2 MousePosition { get; private set; }

        public MenuCommand Poll()
        {
            Keyboard k = Keyboard.current;
            Gamepad g = Gamepad.current;
            Mouse m = Mouse.current;

            MouseMoved = false;
            MousePressed = false;
            if (m != null)
            {
                MousePosition = m.position.ReadValue();
                MouseMoved = m.delta.ReadValue().sqrMagnitude > 0.5f;
                MousePressed = m.leftButton.wasPressedThisFrame;
            }

            if (ConfirmPressed(k, g)) return MenuCommand.Confirm;
            if (BackPressed(k, g)) return MenuCommand.Back;

            MenuCommand direction = ReadDirection(k, g);
            if (direction == MenuCommand.None)
            {
                _held = MenuCommand.None;
                return MenuCommand.None;
            }

            if (direction != _held)
            {
                _held = direction;
                _repeatTimer = FirstRepeat;
                return direction;
            }

            _repeatTimer -= Time.unscaledDeltaTime;
            if (_repeatTimer > 0f) return MenuCommand.None;

            _repeatTimer = RepeatEvery;
            return direction;
        }

        static bool ConfirmPressed(Keyboard k, Gamepad g)
        {
            if (k != null && (k.enterKey.wasPressedThisFrame ||
                              k.numpadEnterKey.wasPressedThisFrame ||
                              k.spaceKey.wasPressedThisFrame))
                return true;

            return g != null && g.buttonSouth.wasPressedThisFrame;
        }

        static bool BackPressed(Keyboard k, Gamepad g)
        {
            if (k != null && (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame))
                return true;

            return g != null && g.buttonEast.wasPressedThisFrame;
        }

        static MenuCommand ReadDirection(Keyboard k, Gamepad g)
        {
            bool up = false, down = false, left = false, right = false;

            if (k != null)
            {
                up |= k.upArrowKey.isPressed || k.wKey.isPressed;
                down |= k.downArrowKey.isPressed || k.sKey.isPressed;
                left |= k.leftArrowKey.isPressed || k.aKey.isPressed;
                right |= k.rightArrowKey.isPressed || k.dKey.isPressed;
            }

            if (g != null)
            {
                Vector2 stick = g.leftStick.ReadValue();
                up |= g.dpad.up.isPressed || stick.y > 0.55f;
                down |= g.dpad.down.isPressed || stick.y < -0.55f;
                left |= g.dpad.left.isPressed || stick.x < -0.55f;
                right |= g.dpad.right.isPressed || stick.x > 0.55f;
            }

            // Vertical wins when a diagonal is held; menus are vertical-first.
            if (up && !down) return MenuCommand.Up;
            if (down && !up) return MenuCommand.Down;
            if (left && !right) return MenuCommand.Left;
            if (right && !left) return MenuCommand.Right;
            return MenuCommand.None;
        }
    }
}
