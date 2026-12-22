using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RiverRider.Graphics;
using RiverRider.Input;

namespace RiverRider.Gameplay
{
    /// <summary>Uma partida: jogador, inimigos, tiros, cenário e pontuação.</summary>
    public sealed class World
    {
        const float BackgroundSpeed = 180f;
        const float DeathDelay = 1.3f;

        readonly GameAssets _assets;
        readonly Random _random = new Random();

        readonly List<Bullet> _bullets = new List<Bullet>();
        readonly List<Enemy> _enemies = new List<Enemy>();
        readonly List<Cloud> _clouds = new List<Cloud>();
        readonly List<Explosion> _explosions = new List<Explosion>();

        Player _player;
        float _backgroundOffset;
        float _enemyTimer;
        float _cloudTimer;
        float _deathTimer;

        public int Score { get; private set; }

        /// <summary>Tempo de partida, em segundos. Controla a dificuldade.</summary>
        public float Elapsed { get; private set; }

        /// <summary>A partida acabou e a animação da explosão do jogador já terminou.</summary>
        public bool IsOver => !_player.Alive && _deathTimer <= 0f;

        public World(GameAssets assets)
        {
            _assets = assets;
            Reset();
        }

        public void Reset()
        {
            _bullets.Clear();
            _enemies.Clear();
            _clouds.Clear();
            _explosions.Clear();

            _player = new Player
            {
                Position = new Vector2(RiverRiderGame.VirtualWidth / 2f, RiverRiderGame.VirtualHeight - 100),
            };

            Score = 0;
            Elapsed = 0f;
            _enemyTimer = 1.0f;
            _cloudTimer = 0.5f;
            _deathTimer = 0f;
        }

        public void Update(float dt, InputState input)
        {
            Elapsed += dt;
            _backgroundOffset = (_backgroundOffset + BackgroundSpeed * dt) % RiverRiderGame.VirtualHeight;

            if (_player.Alive)
                UpdatePlayer(dt, input);
            else
                _deathTimer -= dt;

            SpawnEnemies(dt);
            SpawnClouds(dt);

            UpdateList(_bullets, dt);
            UpdateList(_enemies, dt);
            UpdateList(_clouds, dt);

            for (int i = _explosions.Count - 1; i >= 0; i--)
            {
                _explosions[i].Update(dt);
                if (_explosions[i].Finished)
                    _explosions.RemoveAt(i);
            }

            HandleCollisions();
            RemoveOffscreen();
        }

        void UpdatePlayer(float dt, InputState input)
        {
            Vector2 direction = Vector2.Zero;
            if (input.IsAnyDown(Keys.Left, Keys.A)) direction.X -= 1;
            if (input.IsAnyDown(Keys.Right, Keys.D)) direction.X += 1;
            if (input.IsAnyDown(Keys.Up, Keys.W)) direction.Y -= 1;
            if (input.IsAnyDown(Keys.Down, Keys.S)) direction.Y += 1;

            Vector2 movement = new Vector2(direction.X * Player.HorizontalSpeed, direction.Y * Player.VerticalSpeed) * dt;

            // Toque: o avião segue o dedo (um pouco acima dele, para o dedo não cobrir o avião).
            if (input.IsTouching)
            {
                Vector2 target = input.Pointer - new Vector2(0, 70);
                Vector2 delta = target - _player.Position;
                float maxStep = Player.HorizontalSpeed * 1.4f * dt;
                if (delta.Length() > maxStep)
                    delta = Vector2.Normalize(delta) * maxStep;
                movement = delta;
            }

            _player.Position += movement;

            float halfW = _player.Size.X / 2f;
            float halfH = _player.Size.Y / 2f;
            _player.Position.X = MathHelper.Clamp(_player.Position.X, halfW, RiverRiderGame.VirtualWidth - halfW);
            _player.Position.Y = MathHelper.Clamp(_player.Position.Y, halfH + 40, RiverRiderGame.VirtualHeight - halfH);

            _player.FireTimer -= dt;
            bool wantsToFire = input.IsDown(Keys.Space) || input.IsTouching;
            if (wantsToFire && _player.FireTimer <= 0f)
            {
                _bullets.Add(new Bullet(_player.GunPosition));
                _player.FireTimer = Player.FireCooldown;
            }
        }

        void SpawnEnemies(float dt)
        {
            _enemyTimer -= dt;
            if (_enemyTimer > 0f)
                return;

            // Começa com um inimigo a cada 1,2 s e acelera até 0,35 s.
            float interval = Math.Max(0.35f, 1.2f - Elapsed * 0.015f);
            _enemyTimer = interval * (0.7f + (float)_random.NextDouble() * 0.6f);

            float speedBoost = Math.Min(Elapsed * 2f, 160f);

            if (_random.NextDouble() < 0.35)
            {
                float y = 40 + (float)_random.NextDouble() * 300;
                var velocity = new Vector2(-(240 + speedBoost), 70 + speedBoost * 0.3f);
                _enemies.Add(new Enemy(EnemyKind.Missile, new Vector2(RiverRiderGame.VirtualWidth + 50, y), velocity));
            }
            else
            {
                float x = 60 + (float)_random.NextDouble() * (RiverRiderGame.VirtualWidth - 120);
                var velocity = new Vector2(0, 200 + speedBoost);
                _enemies.Add(new Enemy(EnemyKind.Plane, new Vector2(x, -50), velocity));
            }
        }

        void SpawnClouds(float dt)
        {
            _cloudTimer -= dt;
            if (_cloudTimer > 0f)
                return;

            _cloudTimer = 2f + (float)_random.NextDouble() * 3f;
            float size = 140 + (float)_random.NextDouble() * 120;
            float x = (float)_random.NextDouble() * RiverRiderGame.VirtualWidth;
            float speed = BackgroundSpeed + 60 + (float)_random.NextDouble() * 80;
            float opacity = 0.35f + (float)_random.NextDouble() * 0.3f;
            _clouds.Add(new Cloud(new Vector2(x, -size / 2f), size, speed, opacity));
        }

        void HandleCollisions()
        {
            foreach (Bullet bullet in _bullets)
            {
                if (!bullet.Active)
                    continue;

                foreach (Enemy enemy in _enemies)
                {
                    if (enemy.Active && bullet.Hitbox.Intersects(enemy.Hitbox))
                    {
                        bullet.Active = false;
                        enemy.Active = false;
                        Score += enemy.Points;
                        _explosions.Add(new Explosion(enemy.Position, enemy.Size.X * 1.6f));
                        break;
                    }
                }
            }

            if (!_player.Alive)
                return;

            foreach (Enemy enemy in _enemies)
            {
                if (enemy.Active && _player.Hitbox.Intersects(enemy.Hitbox))
                {
                    enemy.Active = false;
                    _player.Alive = false;
                    _deathTimer = DeathDelay;
                    _explosions.Add(new Explosion(enemy.Position, 90));
                    _explosions.Add(new Explosion(_player.Position, 140));
                    break;
                }
            }
        }

        void RemoveOffscreen()
        {
            var screen = new Rectangle(-200, -300, RiverRiderGame.VirtualWidth + 400, RiverRiderGame.VirtualHeight + 500);
            _bullets.RemoveAll(b => !b.Active || !screen.Intersects(b.Bounds));
            _enemies.RemoveAll(e => !e.Active || !screen.Intersects(e.Bounds));
            _clouds.RemoveAll(c => !screen.Intersects(c.Bounds));
        }

        static void UpdateList<T>(List<T> items, float dt) where T : Entity
        {
            foreach (T item in items)
                item.Update(dt);
        }

        public void Draw(SpriteBatch sb)
        {
            DrawBackground(sb, _assets.Background, _backgroundOffset);

            // Sombras primeiro, para ficarem por baixo de tudo que voa.
            foreach (Enemy enemy in _enemies)
                DrawShadow(sb, TextureOf(enemy), enemy);
            if (_player.Alive)
                DrawShadow(sb, _assets.Player, _player);

            foreach (Bullet bullet in _bullets)
                sb.Draw(_assets.Bullet, bullet.Bounds, Color.White);

            foreach (Enemy enemy in _enemies)
                sb.Draw(TextureOf(enemy), enemy.Bounds, Color.White);

            if (_player.Alive)
                sb.Draw(_assets.Player, _player.Bounds, Color.White);

            foreach (Explosion explosion in _explosions)
                explosion.Draw(sb, _assets.Glow);

            foreach (Cloud cloud in _clouds)
                sb.Draw(_assets.Cloud, cloud.Bounds, Color.White * cloud.Opacity);
        }

        Texture2D TextureOf(Enemy enemy) =>
            enemy.Kind == EnemyKind.Plane ? _assets.EnemyPlane : _assets.Missile;

        /// <summary>Sombra no chão: o próprio sprite em preto translúcido, deslocado e menor.</summary>
        static void DrawShadow(SpriteBatch sb, Texture2D texture, Entity entity)
        {
            Vector2 size = entity.Size * 0.85f;
            Vector2 center = entity.Position + new Vector2(18, 26);
            var rect = new Rectangle((int)(center.X - size.X / 2f), (int)(center.Y - size.Y / 2f), (int)size.X, (int)size.Y);
            sb.Draw(texture, rect, Color.Black * 0.28f);
        }

        /// <summary>Desenha o fundo duas vezes, uma acima da outra, para rolar sem emendas.</summary>
        public static void DrawBackground(SpriteBatch sb, Texture2D texture, float offset)
        {
            int w = RiverRiderGame.VirtualWidth;
            int h = RiverRiderGame.VirtualHeight;
            int y = (int)offset;
            sb.Draw(texture, new Rectangle(0, y, w, h), Color.White);
            sb.Draw(texture, new Rectangle(0, y - h, w, h), Color.White);
        }
    }
}
