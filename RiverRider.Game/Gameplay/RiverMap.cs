using System;

namespace RiverRider.Gameplay
{
    /// <summary>
    /// Posição das margens do rio no cenário. Usa as mesmas fórmulas de bank_x em
    /// tools/sprites/build_sprites.py: se o desenho do rio mudar lá, mude aqui também.
    /// </summary>
    public static class RiverMap
    {
        const float TileHeight = RiverRiderGame.VirtualHeight;
        const float TwoPi = (float)(Math.PI * 2);

        public static float LeftBank(float tileY) => Bank(tileY, 262f, 0f);

        public static float RightBank(float tileY) => Bank(tileY, 538f, 2.1f);

        /// <summary>Converte um Y da tela no Y correspondente dentro do ladrilho do fundo.</summary>
        public static float ToTileY(float screenY, float backgroundOffset)
        {
            float y = (screenY - backgroundOffset) % TileHeight;
            return y < 0 ? y + TileHeight : y;
        }

        static float Bank(float y, float baseX, float phase) =>
            baseX
            + 26f * (float)Math.Sin(TwoPi * y / TileHeight + phase)
            + 10f * (float)Math.Sin(TwoPi * y / (TileHeight / 3f) + phase * 1.7f);
    }
}
