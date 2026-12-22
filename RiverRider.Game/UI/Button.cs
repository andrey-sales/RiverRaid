using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RiverRider.Input;

namespace RiverRider.UI
{
    public sealed class Button
    {
        readonly Texture2D _normal;
        readonly Texture2D _hover;
        readonly Action _onClick;

        public Rectangle Bounds;
        public bool IsHovered { get; private set; }

        public Button(Texture2D normal, Texture2D hover, Rectangle bounds, Action onClick)
        {
            _normal = normal;
            _hover = hover;
            Bounds = bounds;
            _onClick = onClick;
        }

        public bool Update(InputState input)
        {
            var pointer = new Point((int)input.Pointer.X, (int)input.Pointer.Y);
            IsHovered = Bounds.Contains(pointer);

            if (IsHovered && input.PointerPressed)
            {
                _onClick();
                return true;
            }

            return false;
        }

        public void Draw(SpriteBatch sb)
        {
            sb.Draw(IsHovered ? _hover : _normal, Bounds, Color.White);
        }
    }
}
