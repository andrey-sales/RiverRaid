namespace RiverRider
{
    /// <summary>Versão desktop (Windows, macOS, Linux) via SDL2 + OpenGL.</summary>
    public class PlatformRiverRiderGame : RiverRiderGame
    {
        public PlatformRiverRiderGame() : base()
        {
            graphics.PreferredBackBufferWidth = VirtualWidth;
            graphics.PreferredBackBufferHeight = VirtualHeight;
            Window.AllowUserResizing = true;
            Window.Title = "River Rider";
        }
    }
}
