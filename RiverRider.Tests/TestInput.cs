using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using RiverRider.Input;

namespace RiverRider.Tests;

static class TestInput
{
    static readonly TouchCollection NoTouches = new TouchCollection(new TouchLocation[0]);

    public static Vector2 Identity(Vector2 v) => v;

    public static void Frame(this InputState input, params Keys[] keysDown) =>
        input.Update(new KeyboardState(keysDown), Mouse(0, 0, false), NoTouches, Identity);

    public static void MouseFrame(this InputState input, int x, int y, bool leftDown) =>
        input.Update(new KeyboardState(), Mouse(x, y, leftDown), NoTouches, Identity);

    public static void TouchFrame(this InputState input, params (Vector2 Position, TouchLocationState State)[] touches)
    {
        var locations = new TouchLocation[touches.Length];
        for (int i = 0; i < touches.Length; i++)
            locations[i] = new TouchLocation(i + 1, touches[i].State, touches[i].Position);
        input.Update(new KeyboardState(), Mouse(0, 0, false), new TouchCollection(locations), Identity);
    }

    static MouseState Mouse(int x, int y, bool leftDown) =>
        new MouseState(x, y, 0,
            leftDown ? ButtonState.Pressed : ButtonState.Released,
            ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
}
