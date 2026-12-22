namespace RiverRider
{
    /// <summary>Versão web (Blazor WebAssembly + WebGL).</summary>
    public class PlatformRiverRiderGame : RiverRiderGame
    {
        public PlatformRiverRiderGame() : base()
        {
            // No navegador não existe "sair do jogo": o botão Sair fica escondido.
            CanExit = false;
        }
    }
}
