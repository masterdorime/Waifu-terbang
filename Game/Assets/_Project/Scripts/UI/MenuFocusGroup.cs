using System.Collections.Generic;
using UnityEngine;

namespace Sora.UI
{
    /// <summary>
    /// Owns the one focus index for a screen. No EventSystem, no Selectable graph:
    /// keyboard and gamepad both drive this directly, and mouse only asks it to move.
    /// </summary>
    public class MenuFocusGroup
    {
        readonly List<MenuButton> _buttons = new List<MenuButton>(8);
        int _index;

        public int Count => _buttons.Count;
        public int Index => _index;
        public MenuButton Current => _index >= 0 && _index < _buttons.Count ? _buttons[_index] : null;

        public void Add(MenuButton button)
        {
            if (button == null) return;
            _buttons.Add(button);
            button.SetFocused(_buttons.Count - 1 == _index);
        }

        public void Clear()
        {
            for (int i = 0; i < _buttons.Count; i++)
                if (_buttons[i] != null) _buttons[i].SetFocused(false);
            _buttons.Clear();
            _index = 0;
        }

        public void SetIndex(int index)
        {
            if (_buttons.Count == 0) return;
            int next = Mathf.Clamp(index, 0, _buttons.Count - 1);
            if (next == _index) return;
            _buttons[_index].SetFocused(false);
            _index = next;
            _buttons[_index].SetFocused(true);
        }

        public void Move(int delta)
        {
            if (_buttons.Count == 0) return;
            SetIndex((_index + delta + _buttons.Count) % _buttons.Count);
        }

        public void Activate()
        {
            Current?.Activate();
        }

        public void ApplyImmediate()
        {
            for (int i = 0; i < _buttons.Count; i++)
            {
                _buttons[i].SetFocused(i == _index);
                _buttons[i].ApplyFocusImmediate();
            }
        }

        public bool FocusAt(Vector2 screenPosition)
            => FocusAt(screenPosition, out _);

        /// <summary>
        /// Moves focus under the pointer and reports whether the focused control
        /// actually changed. Hover audio must key off this, not every mouse delta.
        /// </summary>
        public bool FocusAt(Vector2 screenPosition, out bool changed)
        {
            changed = false;
            for (int i = 0; i < _buttons.Count; i++)
            {
                if (!_buttons[i].Contains(screenPosition)) continue;
                int previous = _index;
                SetIndex(i);
                changed = previous != _index;
                return true;
            }
            return false;
        }
    }
}
