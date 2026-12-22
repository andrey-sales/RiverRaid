using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace RiverRider.Input
{
    /// <summary>
    /// Junta teclado, mouse e toque num só lugar. O "ponteiro" é o mouse ou o primeiro dedo,
    /// sempre em coordenadas virtuais (800x600), independente do tamanho da janela.
    /// </summary>
    /// <remarks>
    /// O estado do teclado e do mouse é lido uma vez por quadro. Uma tecla apertada e solta entre
    /// duas leituras (toque rápido, aparelho lento) sumiria. Para não perder esses toques, a
    /// plataforma avisa cada tecla/clique assim que acontece (<see cref="QueueKeyPress"/> e
    /// <see cref="QueuePointerPress"/>) e o aviso vale como "apertou" no próximo quadro.
    /// </remarks>
    public sealed class InputState
    {
        KeyboardState _keyboard;
        KeyboardState _previousKeyboard;
        MouseState _mouse;
        MouseState _previousMouse;
        bool _previousTouchDown;

        readonly HashSet<Keys> _queuedKeys = new HashSet<Keys>();
        readonly HashSet<Keys> _pressedThisFrame = new HashSet<Keys>();
        Vector2? _queuedPointer;

        /// <summary>Posição do mouse ou do dedo, em coordenadas virtuais.</summary>
        public Vector2 Pointer { get; private set; }

        /// <summary>Botão do mouse ou dedo pressionado agora.</summary>
        public bool PointerDown { get; private set; }

        /// <summary>Clique ou toque que começou neste quadro.</summary>
        public bool PointerPressed { get; private set; }

        /// <summary>Verdadeiro enquanto há um dedo na tela.</summary>
        public bool IsTouching { get; private set; }

        /// <summary>Avisa que uma tecla desceu agora (evento da janela). Vale no próximo quadro.</summary>
        public void QueueKeyPress(Keys key)
        {
            // Se a tecla já estava apertada na última leitura, é repetição automática do sistema:
            // não conta como um novo toque (senão segurar Esc ficaria pausando e despausando).
            if (_keyboard.IsKeyDown(key))
                return;
            _queuedKeys.Add(key);
        }

        /// <summary>Avisa que houve um clique ou toque agora, na posição da janela. Vale no próximo quadro.</summary>
        public void QueuePointerPress(Vector2 screenPosition)
        {
            if (_queuedPointer == null)
                _queuedPointer = screenPosition;
        }

        /// <summary>Lê o teclado, o mouse e o toque do aparelho.</summary>
        public void Update(Func<Vector2, Vector2> toVirtual) =>
            Update(Keyboard.GetState(), Mouse.GetState(), TouchPanel.GetState(), toVirtual);

        /// <summary>Atualiza a partir de estados já lidos (usado pelos testes).</summary>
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

            // Clique/toque rápido que começou e terminou entre duas leituras.
            if (_queuedPointer is Vector2 queued)
            {
                if (!PointerPressed)
                {
                    PointerPressed = true;
                    Pointer = toVirtual(queued);
                }
                _queuedPointer = null;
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
