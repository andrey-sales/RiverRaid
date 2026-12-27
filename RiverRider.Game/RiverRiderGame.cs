using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RiverRider.Audio;
using RiverRider.Gameplay;
using RiverRider.Graphics;
using RiverRider.Input;
using RiverRider.UI;

namespace RiverRider
{
    public enum GameState
    {
        Menu,
        Instructions,
        Playing,
        Paused,
        GameOver,
    }

    public class RiverRiderGame : Game
    {
        public const int VirtualWidth = 800;
        public const int VirtualHeight = 600;

        static readonly Color TextColor = Color.White;
        static readonly Color HighlightColor = new Color(255, 214, 64);

        protected GraphicsDeviceManager graphics;

        SpriteBatch _spriteBatch;
        RenderTarget2D _scene;
        Rectangle _sceneDestination;

        GameAssets _assets;
        GameSounds _sounds;
        PixelFont _font;
        readonly InputState _input = new InputState();
        readonly List<Button> _menuButtons = new List<Button>();

        World _world;
        GameState _state = GameState.Menu;
        int _highScore;
        bool _newHighScore;

        public bool CanExit { get; protected set; } = true;

        public RiverRiderGame()
        {
            graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;

            Window.KeyDown += (sender, e) => _input.QueueKeyPress(e.Key);
        }

        public void QueuePointerPress(float screenX, float screenY) =>
            _input.QueuePointerPress(new Vector2(screenX, screenY));

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _scene = new RenderTarget2D(GraphicsDevice, VirtualWidth, VirtualHeight);

            _assets = GameAssets.Load(Content, GraphicsDevice);
            _sounds = GameSounds.Load(Content);
            _font = new PixelFont(_assets.Pixel);
            _world = new World(_assets);

            BuildMenu();
        }

        void BuildMenu()
        {
            _menuButtons.Clear();

            int width = _assets.ButtonPlay.Width;
            int height = _assets.ButtonPlay.Height;
            int x = (VirtualWidth - width) / 2;
            int y = 250;
            const int spacing = 95;

            _menuButtons.Add(new Button(_assets.ButtonPlay, _assets.ButtonPlayHover,
                new Rectangle(x, y, width, height), StartGame));
            _menuButtons.Add(new Button(_assets.ButtonHelp, _assets.ButtonHelpHover,
                new Rectangle(x, y + spacing, width, height), () => ChangeScreen(GameState.Instructions)));

            if (CanExit)
            {
                _menuButtons.Add(new Button(_assets.ButtonExit, _assets.ButtonExitHover,
                    new Rectangle(x, y + spacing * 2, width, height), ExitGame));
            }
        }

        protected override void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            dt = Math.Min(dt, 1f / 20f);

            UpdateSceneDestination();
            _input.Update(ScreenToVirtual);

            switch (_state)
            {
                case GameState.Menu:
                    UpdateMenu();
                    break;

                case GameState.Instructions:
                    if (_input.WasAnyPressed(Keys.Escape, Keys.Enter, Keys.Space, Keys.Back) || _input.PointerPressed)
                        ChangeScreen(GameState.Menu);
                    break;

                case GameState.Playing:
                    if (_input.WasAnyPressed(Keys.Escape, Keys.P))
                    {
                        ChangeScreen(GameState.Paused);
                        break;
                    }

                    _world.Update(dt, _input);
                    _sounds.Play(_world.Sounds);
                    if (_world.IsOver)
                        EndGame();
                    break;

                case GameState.Paused:
                    if (_input.WasAnyPressed(Keys.Escape, Keys.P, Keys.Enter) || _input.PointerPressed)
                        ChangeScreen(GameState.Playing);
                    else if (_input.WasPressed(Keys.M))
                        ChangeScreen(GameState.Menu);
                    break;

                case GameState.GameOver:
                    if (_input.WasAnyPressed(Keys.Enter, Keys.Space) || _input.PointerPressed)
                        StartGame();
                    else if (_input.WasAnyPressed(Keys.Escape, Keys.M))
                        ChangeScreen(GameState.Menu);
                    break;
            }

            base.Update(gameTime);
        }

        void UpdateMenu()
        {
            foreach (Button button in _menuButtons)
            {
                if (button.Update(_input))
                    return;
            }

            if (_input.WasAnyPressed(Keys.Enter, Keys.Space))
                StartGame();
            else if (_input.WasPressed(Keys.I))
                ChangeScreen(GameState.Instructions);
            else if (_input.WasPressed(Keys.Escape))
                ExitGame();
        }

        void ChangeScreen(GameState state)
        {
            _state = state;
            _sounds.Play(GameSound.Select);
        }

        void StartGame()
        {
            _world.Reset();
            _newHighScore = false;
            ChangeScreen(GameState.Playing);
        }

        void EndGame()
        {
            if (_world.Score > _highScore)
            {
                _highScore = _world.Score;
                _newHighScore = _world.Score > 0;
            }

            _state = GameState.GameOver;
            _sounds.Play(GameSound.GameOver);
        }

        void ExitGame()
        {
            if (!CanExit)
                return;

            try { Exit(); }
            catch (PlatformNotSupportedException) { }
        }

        protected override void Draw(GameTime gameTime)
        {
            UpdateSceneDestination();

            GraphicsDevice.SetRenderTarget(_scene);
            GraphicsDevice.Clear(Color.Black);
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullCounterClockwise);

            switch (_state)
            {
                case GameState.Menu:
                    DrawMenu();
                    break;
                case GameState.Instructions:
                    DrawInstructions();
                    break;
                case GameState.Playing:
                    _world.Draw(_spriteBatch, _font);
                    DrawHud();
                    break;
                case GameState.Paused:
                    _world.Draw(_spriteBatch, _font);
                    DrawHud();
                    DrawPaused();
                    break;
                case GameState.GameOver:
                    _world.Draw(_spriteBatch, _font);
                    DrawGameOver();
                    break;
            }

            _spriteBatch.End();

            GraphicsDevice.SetRenderTarget(null);
            GraphicsDevice.Clear(Color.Black);
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullCounterClockwise);
            _spriteBatch.Draw(_scene, _sceneDestination, Color.White);
            _spriteBatch.End();

            base.Draw(gameTime);
        }

        void DrawMenu()
        {
            DrawMenuBackground();

            foreach (Button button in _menuButtons)
                button.Draw(_spriteBatch);

            if (_highScore > 0)
                _font.DrawCentered(_spriteBatch, "RECORDE: " + _highScore, VirtualWidth / 2f, 560, 3, HighlightColor);
        }

        void DrawInstructions()
        {
            DrawMenuBackground();
            DrawPanel(new Rectangle(40, 36, 720, 548));

            float cx = VirtualWidth / 2f;
            _font.DrawCentered(_spriteBatch, "COMO JOGAR", cx, 52, 5, HighlightColor);

            _font.DrawCentered(_spriteBatch, "SETAS OU WASD: MOVER   ESPAÇO: ATIRAR", cx, 104, 2, TextColor);
            _font.DrawCentered(_spriteBatch, "Q/E OU 1/2: ARMA A/B   ESC OU P: PAUSAR", cx, 126, 2, TextColor);
            _font.DrawCentered(_spriteBatch, "CELULAR: ARRASTE O DEDO E TOQUE EM A/B", cx, 148, 2, TextColor);

            var rows = new (Texture2D Icon, string Name, string Description, int Points)[]
            {
                (_assets.EnemyPlane, "CAÇA", "DESCE RETO", 10),
                (_assets.Missile, "MÍSSIL", "CRUZA NA DIAGONAL", 20),
                (_assets.Helicopter, "HELICÓPTERO", "ZIGUEZAGUE E TIRO", 15),
                (_assets.Interceptor, "INTERCEPTADOR", "PERSEGUE VOCÊ", 15),
                (_assets.Gunboat, "LANCHA", "MIRA EM VOCÊ DO RIO", 25),
                (_assets.Bomber, "BOMBARDEIRO", "RESISTENTE, TIRO DUPLO", 60),
            };

            float y = 182;
            foreach (var row in rows)
            {
                DrawIcon(row.Icon, new Vector2(100, y + 7), 30);
                _font.DrawShadowed(_spriteBatch, row.Name, new Vector2(135, y), 2, HighlightColor);
                _font.DrawShadowed(_spriteBatch, row.Description, new Vector2(330, y), 2, TextColor);

                string points = row.Points + " PTS";
                float px = 735 - _font.Measure(points, 2);
                _font.DrawShadowed(_spriteBatch, points, new Vector2(px, y), 2, TextColor);
                y += 31;
            }

            _font.DrawCentered(_spriteBatch, "POWER-UPS: A ARMA NOVA ENTRA NO LUGAR DA SELECIONADA", cx, 380, 2, HighlightColor);

            var powerUps = (PowerUpType[])Enum.GetValues(typeof(PowerUpType));
            for (int i = 0; i < powerUps.Length; i++)
            {
                float x = 136 + i * 132;
                World.DrawPowerUpBadge(_spriteBatch, _assets, _font, powerUps[i], new Vector2(x, 428), 40f, 3);
                _font.DrawCentered(_spriteBatch, PowerUp.Label(powerUps[i]), x, 456, 2, PowerUp.Color(powerUps[i]));
            }

            _font.DrawCentered(_spriteBatch, "ESCUDO: AGUENTA UM GOLPE   RÁPIDO: TIRO 2X", cx, 488, 2, TextColor);
            _font.DrawCentered(_spriteBatch, "SEM ESCUDO, UMA BATIDA OU TIRO ACABA O JOGO!", cx, 518, 2, new Color(255, 120, 100));
            _font.DrawCentered(_spriteBatch, "CLIQUE OU ENTER PARA VOLTAR", cx, 552, 2, HighlightColor);
        }

        void DrawIcon(Texture2D texture, Vector2 center, float box)
        {
            float scale = Math.Min(box / texture.Width, box / texture.Height);
            var origin = new Vector2(texture.Width / 2f, texture.Height / 2f);
            _spriteBatch.Draw(texture, center, null, Color.White, 0f, origin, scale, SpriteEffects.None, 0f);
        }

        void DrawMenuBackground()
        {
            _spriteBatch.Draw(_assets.MenuBackground, new Rectangle(0, 0, VirtualWidth, VirtualHeight), Color.White);
        }

        void DrawHud()
        {
            _font.DrawShadowed(_spriteBatch, "PONTOS: " + _world.Score, new Vector2(14, 12), 3, TextColor);

            if (_highScore > 0)
            {
                string record = "RECORDE: " + _highScore;
                float x = VirtualWidth - 14 - _font.Measure(record, 2);
                _font.DrawShadowed(_spriteBatch, record, new Vector2(x, 16), 2, HighlightColor);
            }

            Player player = _world.Player;
            float effectY = 46;
            if (player.Shielded)
            {
                _font.DrawShadowed(_spriteBatch, "ESCUDO " + Math.Ceiling(player.ShieldTime), new Vector2(14, effectY), 2,
                    PowerUp.Color(PowerUpType.Shield));
                effectY += 20;
            }
            if (player.RapidTime > 0f)
            {
                _font.DrawShadowed(_spriteBatch, "RÁPIDO " + Math.Ceiling(player.RapidTime), new Vector2(14, effectY), 2,
                    PowerUp.Color(PowerUpType.Rapid));
            }

            for (int slot = 0; slot < WeaponSlots.Count; slot++)
                DrawWeaponSlot(slot, player.Slots[slot], slot == player.SelectedSlot);
        }

        void DrawWeaponSlot(int slot, WeaponType weapon, bool selected)
        {
            Rectangle area = WeaponSlots.Get(slot);
            _spriteBatch.Draw(_assets.Pixel, area, (selected ? new Color(10, 30, 60) : Color.Black) * (selected ? 0.75f : 0.45f));

            int border = selected ? 3 : 2;
            Color edge = selected ? HighlightColor : Color.White * 0.35f;
            _spriteBatch.Draw(_assets.Pixel, new Rectangle(area.X, area.Y, area.Width, border), edge);
            _spriteBatch.Draw(_assets.Pixel, new Rectangle(area.X, area.Bottom - border, area.Width, border), edge);
            _spriteBatch.Draw(_assets.Pixel, new Rectangle(area.X, area.Y, border, area.Height), edge);
            _spriteBatch.Draw(_assets.Pixel, new Rectangle(area.Right - border, area.Y, border, area.Height), edge);

            Color labelColor = selected ? HighlightColor : Color.White * 0.7f;
            _font.DrawShadowed(_spriteBatch, WeaponSlots.Label(slot), new Vector2(area.X + 10, area.Y + 8), 4, labelColor);
            _font.Draw(_spriteBatch, WeaponSlots.Key(slot), new Vector2(area.X + 14, area.Y + 41), 1, Color.White * 0.6f);

            Color nameColor = selected ? Weapons.Color(weapon) : Weapons.Color(weapon) * 0.6f;
            _font.DrawShadowed(_spriteBatch, Weapons.Name(weapon), new Vector2(area.X + 46, area.Y + 21), 2, nameColor);

            DrawWeaponIcon(weapon, new Vector2(area.Right - 18, area.Center.Y), selected ? 1f : 0.55f);
        }

        void DrawWeaponIcon(WeaponType weapon, Vector2 center, float alpha)
        {
            Color tint = Color.White * alpha;
            switch (weapon)
            {
                case WeaponType.Spread:
                    foreach (float angle in new[] { -0.35f, 0f, 0.35f })
                    {
                        Vector2 offset = new Vector2((float)Math.Sin(angle), -(float)Math.Cos(angle)) * 6f;
                        Enemy.DrawSprite(_spriteBatch, _assets.Bullet, center + offset, new Vector2(7, 18), angle, tint);
                    }
                    break;
                case WeaponType.Laser:
                    Enemy.DrawSprite(_spriteBatch, _assets.Laser, center, new Vector2(8, 36), 0f, tint);
                    break;
                case WeaponType.Rocket:
                    Enemy.DrawSprite(_spriteBatch, _assets.Rocket, center, new Vector2(13, 34), 0f, tint);
                    break;
                default:
                    Enemy.DrawSprite(_spriteBatch, _assets.Bullet, center, new Vector2(10, 26), 0f, tint);
                    break;
            }
        }

        void DrawPaused()
        {
            _spriteBatch.Draw(_assets.Pixel, new Rectangle(0, 0, VirtualWidth, VirtualHeight), Color.Black * 0.5f);
            float cx = VirtualWidth / 2f;
            _font.DrawCentered(_spriteBatch, "PAUSADO", cx, 230, 6, HighlightColor);
            _font.DrawCentered(_spriteBatch, "ESC, P OU CLIQUE: CONTINUAR", cx, 320, 3, TextColor);
            _font.DrawCentered(_spriteBatch, "M: VOLTAR AO MENU", cx, 360, 3, TextColor);
        }

        void DrawGameOver()
        {
            _spriteBatch.Draw(_assets.Pixel, new Rectangle(0, 0, VirtualWidth, VirtualHeight), Color.Black * 0.55f);
            float cx = VirtualWidth / 2f;
            _font.DrawCentered(_spriteBatch, "FIM DE JOGO", cx, 170, 7, new Color(255, 90, 70));
            _font.DrawCentered(_spriteBatch, "PONTOS: " + _world.Score, cx, 270, 4, TextColor);

            if (_newHighScore)
                _font.DrawCentered(_spriteBatch, "NOVO RECORDE!", cx, 320, 4, HighlightColor);
            else
                _font.DrawCentered(_spriteBatch, "RECORDE: " + _highScore, cx, 320, 3, HighlightColor);

            _font.DrawCentered(_spriteBatch, "ENTER OU CLIQUE: JOGAR DE NOVO", cx, 410, 3, TextColor);
            _font.DrawCentered(_spriteBatch, "ESC OU M: MENU", cx, 450, 3, TextColor);
        }

        void DrawPanel(Rectangle area)
        {
            _spriteBatch.Draw(_assets.Pixel, area, new Color(10, 30, 60) * 0.8f);
            const int border = 3;
            Color edge = HighlightColor * 0.9f;
            _spriteBatch.Draw(_assets.Pixel, new Rectangle(area.X, area.Y, area.Width, border), edge);
            _spriteBatch.Draw(_assets.Pixel, new Rectangle(area.X, area.Bottom - border, area.Width, border), edge);
            _spriteBatch.Draw(_assets.Pixel, new Rectangle(area.X, area.Y, border, area.Height), edge);
            _spriteBatch.Draw(_assets.Pixel, new Rectangle(area.Right - border, area.Y, border, area.Height), edge);
        }

        void UpdateSceneDestination()
        {
            PresentationParameters pp = GraphicsDevice.PresentationParameters;
            int backWidth = Math.Max(1, pp.BackBufferWidth);
            int backHeight = Math.Max(1, pp.BackBufferHeight);

            float scale = Math.Min(backWidth / (float)VirtualWidth, backHeight / (float)VirtualHeight);
            int width = (int)(VirtualWidth * scale);
            int height = (int)(VirtualHeight * scale);
            _sceneDestination = new Rectangle((backWidth - width) / 2, (backHeight - height) / 2, width, height);
        }

        Vector2 ScreenToVirtual(Vector2 screen)
        {
            if (_sceneDestination.Width == 0 || _sceneDestination.Height == 0)
                return screen;

            float x = (screen.X - _sceneDestination.X) * VirtualWidth / (float)_sceneDestination.Width;
            float y = (screen.Y - _sceneDestination.Y) * VirtualHeight / (float)_sceneDestination.Height;
            return new Vector2(x, y);
        }
    }
}
