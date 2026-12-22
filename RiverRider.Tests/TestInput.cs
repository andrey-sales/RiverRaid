using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using RiverRider.Input;

namespace RiverRider.Tests;

/// <summary>Simula um quadro de entrada sem janela nem hardware.</summary>
static class TestInput
{
    static readonly TouchCollection NoTouches = new TouchCollection(new TouchLocation[0]);

    /// <summary>Janela do mesmo tamanho da resolução virtual: tela e virtual coincidem.</summary>
    public static Vector2 Identity(Vector2 v) => v;

    public static void Frame(this InputState input, params Keys[] keysDown) =>
        input.Update(new KeyboardState(keysDown), Mouse(0, 0, false), NoTouches, Identity);

    public static void MouseFrame(this InputState input, int x, int y, bool leftDown) =>
        input.Update(new KeyboardState(), Mouse(x, y, leftDown), NoTouches, Identity);

    static MouseState Mouse(int x, int y, bool leftDown) =>
        new MouseState(x, y, 0,
            leftDown ? ButtonState.Pressed : ButtonState.Released,
            ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
}
