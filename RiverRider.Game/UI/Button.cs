using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RiverRider.Input;

namespace RiverRider.UI
{
    /// <summary>Botão de menu com imagem normal e imagem de destaque (mouse em cima).</summary>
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

        /// <summary>Atualiza o destaque e dispara a ação no clique. Retorna true se foi clicado.</summary>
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
