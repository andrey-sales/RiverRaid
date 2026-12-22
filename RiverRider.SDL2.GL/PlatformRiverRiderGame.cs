namespace RiverRider
{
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
