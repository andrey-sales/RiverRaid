using Microsoft.JSInterop;
using Microsoft.Xna.Framework;

namespace RiverRider.Pages
{
    public partial class Index
    {
        Game _game;

        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);

            if (firstRender)
            {
                JsRuntime.InvokeAsync<object>("initRenderJS", DotNetObjectReference.Create(this));
            }
        }

        [JSInvokable]
        public void TickDotNet()
        {
            if (_game == null)
            {
                _game = new PlatformRiverRiderGame();
                _game.Run();
            }

            _game.Tick();
        }

        /// <summary>Clique ou toque no canvas, avisado pelo JS assim que acontece (pixels do canvas).</summary>
        [JSInvokable]
        public void PointerPressedDotNet(float x, float y)
        {
            if (_game is RiverRiderGame game)
                game.QueuePointerPress(x, y);
        }
    }
}
