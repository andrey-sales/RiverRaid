using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RiverRider.Graphics
{
    /// <summary>
    /// Fonte bitmap 5x7 desenhada com retângulos. Dispensa SpriteFont,
    /// que dependeria de fontes instaladas na máquina que compila o conteúdo.
    /// Suporta letras maiúsculas (com acentos comuns do português), dígitos e pontuação básica.
    /// </summary>
    public sealed class PixelFont
    {
        const int GlyphWidth = 5;
        const int GlyphHeight = 7;
        const int Advance = GlyphWidth + 1;

        readonly Texture2D _pixel;

        public PixelFont(Texture2D pixel)
        {
            _pixel = pixel;
        }

        /// <summary>Altura de uma linha, incluindo espaço para acentos.</summary>
        public int LineHeight(int scale) => (GlyphHeight + 4) * scale;

        public int Measure(string text, int scale)
        {
            if (string.IsNullOrEmpty(text))
                return 0;
            return (text.Length * Advance - 1) * scale;
        }

        public void Draw(SpriteBatch sb, string text, Vector2 position, int scale, Color color)
        {
            int x = (int)position.X;
            int y = (int)position.Y;

            foreach (char raw in text)
            {
                char c = char.ToUpperInvariant(raw);
                char baseChar = Decompose(c, out string[] accent, out bool cedilla);

                if (Glyphs.TryGetValue(baseChar, out string[] rows))
                    DrawRows(sb, rows, x, y, scale, color);

                if (accent != null)
                    DrawRows(sb, accent, x, y - 3 * scale, scale, color);

                if (cedilla)
                    DrawRows(sb, Cedilla, x, y + GlyphHeight * scale, scale, color);

                x += Advance * scale;
            }
        }

        /// <summary>Desenha com uma sombra deslocada, para legibilidade sobre o cenário.</summary>
        public void DrawShadowed(SpriteBatch sb, string text, Vector2 position, int scale, Color color)
        {
            Draw(sb, text, position + new Vector2(scale, scale), scale, Color.Black * 0.7f);
            Draw(sb, text, position, scale, color);
        }

        public void DrawCentered(SpriteBatch sb, string text, float centerX, float y, int scale, Color color)
        {
            float x = centerX - Measure(text, scale) / 2f;
            DrawShadowed(sb, text, new Vector2(x, y), scale, color);
        }

        void DrawRows(SpriteBatch sb, string[] rows, int x, int y, int scale, Color color)
        {
            for (int row = 0; row < rows.Length; row++)
            {
                string line = rows[row];
                for (int col = 0; col < line.Length; col++)
                {
                    if (line[col] == '#')
                        sb.Draw(_pixel, new Rectangle(x + col * scale, y + row * scale, scale, scale), color);
                }
            }
        }

        static char Decompose(char c, out string[] accent, out bool cedilla)
        {
            accent = null;
            cedilla = false;
            switch (c)
            {
                case 'Á': accent = Acute; return 'A';
                case 'À': accent = Grave; return 'A';
                case 'Â': accent = Circumflex; return 'A';
                case 'Ã': accent = Tilde; return 'A';
                case 'É': accent = Acute; return 'E';
                case 'Ê': accent = Circumflex; return 'E';
                case 'Í': accent = Acute; return 'I';
                case 'Ó': accent = Acute; return 'O';
                case 'Ô': accent = Circumflex; return 'O';
                case 'Õ': accent = Tilde; return 'O';
                case 'Ú': accent = Acute; return 'U';
                case 'Ç': cedilla = true; return 'C';
                default: return c;
            }
        }

        static readonly string[] Acute = { "...#.", "..#.." };
        static readonly string[] Grave = { ".#...", "..#.." };
        static readonly string[] Circumflex = { "..#..", ".#.#." };
        static readonly string[] Tilde = { ".##.#", "#.##." };
        static readonly string[] Cedilla = { "..#..", ".#..." };

        static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['B'] = new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." },
            ['C'] = new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." },
            ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
            ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
            ['F'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." },
            ['G'] = new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####" },
            ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['I'] = new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." },
            ['J'] = new[] { "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.." },
            ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
            ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
            ['M'] = new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" },
            ['N'] = new[] { "#...#", "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#" },
            ['O'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['P'] = new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." },
            ['Q'] = new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" },
            ['R'] = new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
            ['S'] = new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
            ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
            ['U'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['V'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." },
            ['W'] = new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "#.#.#", ".#.#." },
            ['X'] = new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" },
            ['Y'] = new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." },
            ['Z'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" },
            ['0'] = new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." },
            ['1'] = new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
            ['2'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" },
            ['3'] = new[] { "#####", "...#.", "..#..", "...#.", "....#", "#...#", ".###." },
            ['4'] = new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
            ['5'] = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            ['6'] = new[] { "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###." },
            ['7'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
            ['8'] = new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
            ['9'] = new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." },
            [':'] = new[] { ".....", "..#..", "..#..", ".....", "..#..", "..#..", "....." },
            ['.'] = new[] { ".....", ".....", ".....", ".....", ".....", "..#..", "..#.." },
            [','] = new[] { ".....", ".....", ".....", ".....", "..#..", "..#..", ".#..." },
            ['!'] = new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." },
            ['?'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." },
            ['-'] = new[] { ".....", ".....", ".....", "#####", ".....", ".....", "....." },
            ['/'] = new[] { "....#", "....#", "...#.", "..#..", ".#...", "#....", "#...." },
            ['('] = new[] { "...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#." },
            [')'] = new[] { ".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#..." },
        };
    }
}
