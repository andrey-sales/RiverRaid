using System;
using Microsoft.Xna.Framework;

namespace RiverRider
{
    public static class Program
    {
        [STAThread]
        static void Main()
        {
            using (Game game = new PlatformRiverRiderGame())
                game.Run();
        }
    }
}
