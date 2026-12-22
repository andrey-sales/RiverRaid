using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace RiverRider.Input
{
    /// <summary>
    /// Junta teclado, mouse e toque num só lugar. O "ponteiro" é o mouse ou o primeiro dedo,
    /// sempre em coordenadas virtuais (800x600), independente do tamanho da janela.
    /// </summary>
    public sealed class InputState
    {
        KeyboardState _keyboard;
        KeyboardState _previousKeyboard;
        MouseState _mouse;
        MouseState _previousMouse;
        bool _previousTouchDown;

        /// <summary>Posição do mouse ou do dedo, em coordenadas virtuais.</summary>
        public Vector2 Pointer { get; private set; }

        /// <summary>Botão do mouse ou dedo pressionado agora.</summary>
        public bool PointerDown { get; private set; }

        /// <summary>Clique ou toque que começou neste quadro.</summary>
        public bool PointerPressed { get; private set; }

        /// <summary>Verdadeiro enquanto há um dedo na tela.</summary>
        public bool IsTouching { get; private set; }

        public void Update(Func<Vector2, Vector2> toVirtual)
        {
            _previousKeyboard = _keyboard;
            _keyboard = Keyboard.GetState();

            _previousMouse = _mouse;
            _mouse = Mouse.GetState();

            TouchCollection touches = TouchPanel.GetState();
            bool touchDown = false;
            Vector2 touchPosition = Vector2.Zero;
            foreach (TouchLocation touch in touches)
            {
                if (touch.State == TouchLocationState.Pressed || touch.State == TouchLocationState.Moved)
                {
                    touchDown = true;
                    touchPosition = touch.Position;
                    break;
                }
            }

            if (touchDown)
            {
                IsTouching = true;
                Pointer = toVirtual(touchPosition);
                PointerDown = true;
                PointerPressed = !_previousTouchDown;
            }
            else
            {
                IsTouching = false;
                Pointer = toVirtual(new Vector2(_mouse.X, _mouse.Y));
                PointerDown = _mouse.LeftButton == ButtonState.Pressed;
                PointerPressed = PointerDown && _previousMouse.LeftButton == ButtonState.Released
                                 && !_previousTouchDown;
            }

            _previousTouchDown = touchDown;
        }

        public bool IsDown(Keys key) => _keyboard.IsKeyDown(key);

        public bool WasPressed(Keys key) => _keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);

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
