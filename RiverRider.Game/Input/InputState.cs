using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace RiverRider.Input
{
    public sealed class InputState
    {
        KeyboardState _keyboard;
        KeyboardState _previousKeyboard;
        MouseState _mouse;
        MouseState _previousMouse;
        bool _previousTouchDown;

        readonly HashSet<Keys> _queuedKeys = new HashSet<Keys>();
        readonly HashSet<Keys> _pressedThisFrame = new HashSet<Keys>();
        readonly List<Vector2> _queuedPointers = new List<Vector2>();
        readonly List<Vector2> _touchPoints = new List<Vector2>();
        readonly List<Vector2> _pressedPoints = new List<Vector2>();

        public Vector2 Pointer { get; private set; }

        public bool PointerDown { get; private set; }

        public bool PointerPressed { get; private set; }

        public bool IsTouching { get; private set; }

        public IReadOnlyList<Vector2> TouchPoints => _touchPoints;

        public IReadOnlyList<Vector2> PressedPoints => _pressedPoints;

        public void QueueKeyPress(Keys key)
        {
            if (_keyboard.IsKeyDown(key))
                return;
            _queuedKeys.Add(key);
        }

        public void QueuePointerPress(Vector2 screenPosition) => _queuedPointers.Add(screenPosition);

        public void Update(Func<Vector2, Vector2> toVirtual) =>
            Update(Keyboard.GetState(), Mouse.GetState(), TouchPanel.GetState(), toVirtual);

        public void Update(KeyboardState keyboard, MouseState mouse, TouchCollection touches, Func<Vector2, Vector2> toVirtual)
        {
            _previousKeyboard = _keyboard;
            _keyboard = keyboard;

            _previousMouse = _mouse;
            _mouse = mouse;

            _pressedThisFrame.Clear();
            foreach (Keys key in _keyboard.GetPressedKeys())
                if (_previousKeyboard.IsKeyUp(key))
                    _pressedThisFrame.Add(key);
            _pressedThisFrame.UnionWith(_queuedKeys);
            _queuedKeys.Clear();

            _touchPoints.Clear();
            _pressedPoints.Clear();
            foreach (TouchLocation touch in touches)
            {
                if (touch.State != TouchLocationState.Pressed && touch.State != TouchLocationState.Moved)
                    continue;

                Vector2 point = toVirtual(touch.Position);
                _touchPoints.Add(point);
                if (touch.State == TouchLocationState.Pressed)
                    _pressedPoints.Add(point);
            }

            bool touchDown = _touchPoints.Count > 0;
            if (touchDown)
            {
                IsTouching = true;
                Pointer = _touchPoints[0];
                PointerDown = true;
                PointerPressed = !_previousTouchDown;
                if (PointerPressed && _pressedPoints.Count == 0)
                    _pressedPoints.Add(Pointer);
            }
            else
            {
                IsTouching = false;
                Pointer = toVirtual(new Vector2(_mouse.X, _mouse.Y));
                PointerDown = _mouse.LeftButton == ButtonState.Pressed;
                PointerPressed = PointerDown && _previousMouse.LeftButton == ButtonState.Released
                                 && !_previousTouchDown;
                if (PointerPressed)
                    _pressedPoints.Add(Pointer);
            }

            if (_queuedPointers.Count > 0)
            {
                if (!PointerPressed)
                {
                    PointerPressed = true;
                    Pointer = toVirtual(_queuedPointers[0]);
                }
                foreach (Vector2 queued in _queuedPointers)
                    _pressedPoints.Add(toVirtual(queued));
                _queuedPointers.Clear();
            }

            _previousTouchDown = touchDown;
        }

        public bool IsDown(Keys key) => _keyboard.IsKeyDown(key);

        public bool WasPressed(Keys key) => _pressedThisFrame.Contains(key);

        public bool WasAnyPressed(params Keys[] keys)
        {
            foreach (Keys key in keys)
                if (WasPressed(key))
                    return true;
            return false;
        }

        public bool IsAnyDown(params Keys[] keys)
        {
            foreach (Keys key in keys)
                if (IsDown(key))
                    return true;
            return false;
        }
    }
}
