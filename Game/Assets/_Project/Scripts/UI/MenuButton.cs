using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sora.UI
{
    /// <summary>
    /// One focusable menu row. Focus is shown by a signal-yellow marker and a label lift,
    /// never by a rounded card or a glow.
    /// </summary>
    public class MenuButton : MonoBehaviour
    {
        RectTransform _rect;
        TMP_Text _label;
        TMP_Text _prefix;
        TMP_Text _suffix;
        Image _marker;
        Image _underline;
        Image _background;
        Image _focusFrame;

        Color _idleColor;
        Color _focusColor;
        Color _markerColor;

        float _focus;
        float _target;
        Action _action;

        public bool IsFocused => _target > 0.5f;

        public void Configure(RectTransform rect, TMP_Text label, TMP_Text prefix, TMP_Text suffix,
            Image marker, Image underline, Image background,
            Color idleColor, Color focusColor, Color markerColor, Action action,
            Image focusFrame = null)
        {
            _rect = rect;
            _label = label;
            _prefix = prefix;
            _suffix = suffix;
            _marker = marker;
            _underline = underline;
            _background = background;
            _focusFrame = focusFrame;
            _idleColor = idleColor;
            _focusColor = focusColor;
            _markerColor = markerColor;
            _action = action;
        }

        public void SetFocused(bool focused)
        {
            _target = focused ? 1f : 0f;
        }

        public void ApplyFocusImmediate()
        {
            _focus = _target;
            ApplyFocus();
        }

        public void Activate()
        {
            _action?.Invoke();
        }

        public bool Contains(Vector2 screenPosition)
        {
            return _rect != null && RectTransformUtility.RectangleContainsScreenPoint(_rect, screenPosition, null);
        }

        void Update()
        {
            if (Mathf.Approximately(_focus, _target)) return;

            _focus = Mathf.MoveTowards(_focus, _target, Time.unscaledDeltaTime / MenuTheme.FocusSeconds);
            ApplyFocus();
        }

        void ApplyFocus()
        {
            if (_label != null)
                _label.color = Color.Lerp(_idleColor, _focusColor, _focus);

            if (_prefix != null)
                _prefix.color = Color.Lerp(MenuTheme.Alpha(MenuTheme.A4, 1f), _markerColor, _focus);

            if (_suffix != null)
                _suffix.color = Color.Lerp(MenuTheme.Alpha(MenuTheme.A4, 1f), _markerColor, _focus);

            if (_marker != null)
            {
                var c = _markerColor;
                c.a *= _focus;
                _marker.color = c;
                _marker.rectTransform.localScale = new Vector3(Mathf.Max(0.001f, _focus), 1f, 1f);
            }

            if (_underline != null)
            {
                var c = _markerColor;
                c.a *= _focus * 0.85f;
                _underline.color = c;
            }

            if (_background != null)
            {
                var c = MenuTheme.Alpha(MenuTheme.A2, 0.42f * _focus);
                _background.color = c;
            }

            if (_focusFrame != null)
            {
                var c = _markerColor;
                c.a = _focus;
                _focusFrame.color = c;
            }
        }
    }
}
