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
    public sealed class World : IBattlefield
    {
        const float BackgroundSpeed = 180f;
        const float DeathDelay = 1.3f;

        // A partir de quantos segundos cada inimigo começa a aparecer.
        const float HelicopterFrom = 10f;
        const float InterceptorFrom = 20f;
        const float GunboatFrom = 30f;
        const float FirstBomberAt = 45f;
        const float BomberInterval = 35f;

        readonly GameAssets _assets;
        readonly Random _random;

        readonly List<Bullet> _bullets = new List<Bullet>();
        readonly List<EnemyBullet> _enemyBullets = new List<EnemyBullet>();
        readonly List<Enemy> _enemies = new List<Enemy>();
        readonly List<Cloud> _clouds = new List<Cloud>();
        readonly List<Explosion> _explosions = new List<Explosion>();
        readonly List<(float Weight, Func<float, Enemy> Create)> _spawnTable = new List<(float, Func<float, Enemy>)>();

        Player _player;
        float _backgroundOffset;
        float _enemyTimer;
        float _cloudTimer;
        float _deathTimer;
        float _nextBomberAt;

        public int Score { get; private set; }

        /// <summary>Tempo de partida, em segundos. Controla a dificuldade.</summary>
        public float Elapsed { get; private set; }

        /// <summary>A partida acabou e a animação da explosão do jogador já terminou.</summary>
        public bool IsOver => !_player.Alive && _deathTimer <= 0f;

        // IBattlefield
        public Vector2 PlayerPosition => _player.Position;
        public bool PlayerAlive => _player.Alive;
        public float ScrollSpeed => BackgroundSpeed;
        public float BackgroundOffset => _backgroundOffset;

        public void FireEnemyBullet(Vector2 position, Vector2 velocity) =>
            _enemyBullets.Add(new EnemyBullet(position, velocity));

        // Acesso para os testes (RiverRider.Tests).
        internal IReadOnlyList<Enemy> Enemies => _enemies;
        internal IReadOnlyList<Bullet> Bullets => _bullets;
        internal IReadOnlyList<EnemyBullet> EnemyBullets => _enemyBullets;
        internal void AddEnemy(Enemy enemy) => _enemies.Add(enemy);
        internal void MovePlayer(Vector2 position) => _player.Position = position;

        /// <param name="assets">Texturas, usadas só em <see cref="Draw"/>.</param>
        /// <param name="random">Sorteios da partida; os testes passam um com semente fixa.</param>
        public World(GameAssets assets, Random random = null)
        {
            _assets = assets;
            _random = random ?? new Random();
            Reset();
        }

        public void Reset()
        {
            _bullets.Clear();
            _enemyBullets.Clear();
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
            _nextBomberAt = FirstBomberAt;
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

            foreach (Bullet bullet in _bullets)
                bullet.Update(dt);
            foreach (EnemyBullet bullet in _enemyBullets)
                bullet.Update(dt);
            foreach (Cloud cloud in _clouds)
                cloud.Update(dt);

            // Inimigos podem atirar durante o Tick: os tiros vão para outra lista.
            foreach (Enemy enemy in _enemies)
                enemy.Tick(dt, this);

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
            // WasPressed garante o tiro mesmo num toque rápido em Espaço (mais curto que um quadro).
            bool wantsToFire = input.IsDown(Keys.Space) || input.WasPressed(Keys.Space) || input.IsTouching;
            if (wantsToFire && _player.FireTimer <= 0f)
            {
                _bullets.Add(new Bullet(_player.GunPosition));
                _player.FireTimer = Player.FireCooldown;
            }
        }

        // ------------------------------------------------------------ inimigos

        void SpawnEnemies(float dt)
        {
            if (Elapsed >= _nextBomberAt)
            {
                _nextBomberAt += BomberInterval;
                float x = 200 + (float)_random.NextDouble() * (RiverRiderGame.VirtualWidth - 400);
                _enemies.Add(new Bomber(new Vector2(x, -90)));
                // Um respiro: o bombardeiro já é ameaça suficiente por um instante.
                _enemyTimer = Math.Max(_enemyTimer, 1.5f);
            }

            _enemyTimer -= dt;
            if (_enemyTimer > 0f)
                return;

            // Começa com um inimigo a cada 1,2 s e acelera até 0,4 s.
            float interval = Math.Max(0.4f, 1.2f - Elapsed * 0.012f);
            _enemyTimer = interval * (0.7f + (float)_random.NextDouble() * 0.6f);

            float speedBoost = Math.Min(Elapsed * 2f, 160f);
            _enemies.Add(PickEnemy()(speedBoost));
        }

        Func<float, Enemy> PickEnemy()
        {
            _spawnTable.Clear();
            AddSpawn(5f, NewPlane);
            AddSpawn(3f, NewMissile);
            if (Elapsed >= HelicopterFrom) AddSpawn(2.5f, NewHelicopter);
            if (Elapsed >= InterceptorFrom) AddSpawn(2.5f, NewInterceptor);
            if (Elapsed >= GunboatFrom) AddSpawn(1.5f, NewGunboat);

            float total = 0f;
            foreach (var entry in _spawnTable)
                total += entry.Weight;

            float roll = (float)_random.NextDouble() * total;
            foreach (var entry in _spawnTable)
            {
                roll -= entry.Weight;
                if (roll <= 0f)
                    return entry.Create;
            }

            return _spawnTable[0].Create;
        }

        void AddSpawn(float weight, Func<float, Enemy> create) => _spawnTable.Add((weight, create));

        float RandomX(float margin) =>
            margin + (float)_random.NextDouble() * (RiverRiderGame.VirtualWidth - 2 * margin);

        Enemy NewPlane(float boost) =>
            new EnemyPlane(new Vector2(RandomX(60), -50), 200 + boost);

        Enemy NewMissile(float boost)
        {
            float y = 40 + (float)_random.NextDouble() * 300;
            var velocity = new Vector2(-(240 + boost), 70 + boost * 0.3f);
            return new EnemyMissile(new Vector2(RiverRiderGame.VirtualWidth + 50, y), velocity);
        }

        Enemy NewHelicopter(float boost) =>
            new Helicopter(new Vector2(RandomX(160), -60), (float)(_random.NextDouble() * Math.PI * 2));

        Enemy NewInterceptor(float boost) =>
            new Interceptor(new Vector2(RandomX(80), -50), 260 + boost * 0.5f);

        Enemy NewGunboat(float boost) =>
            new Gunboat(-70, 0.3f + (float)_random.NextDouble() * 0.4f);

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

        // ------------------------------------------------------------ colisões

        void HandleCollisions()
        {
            foreach (Bullet bullet in _bullets)
            {
                if (!bullet.Active)
                    continue;

                foreach (Enemy enemy in _enemies)
                {
                    if (!enemy.Active || !bullet.Hitbox.Intersects(enemy.Hitbox))
                        continue;

                    bullet.Active = false;
                    if (enemy.TakeHit(1))
                        Destroy(enemy);
                    else
                        _explosions.Add(new Explosion(bullet.Position, 26));
                    break;
                }
            }

            if (!_player.Alive)
                return;

            foreach (Enemy enemy in _enemies)
            {
                if (enemy.Active && !enemy.IsGround && _player.Hitbox.Intersects(enemy.Hitbox))
                {
                    if (enemy.TakeHit(3))
                        Destroy(enemy, scored: false);
                    KillPlayer();
                    return;
                }
            }

            foreach (EnemyBullet bullet in _enemyBullets)
            {
                if (bullet.Active && _player.Hitbox.Intersects(bullet.Hitbox))
                {
                    bullet.Active = false;
                    KillPlayer();
                    return;
                }
            }
        }

        void Destroy(Enemy enemy, bool scored = true)
        {
            enemy.Active = false;
            if (scored)
                Score += enemy.Points;

            _explosions.Add(new Explosion(enemy.Position, enemy.Size.X * 1.6f));

            if (enemy is Bomber)
            {
                // Explosão em cadeia para o inimigo grande.
                _explosions.Add(new Explosion(enemy.Position + new Vector2(-60, 5), 110));
                _explosions.Add(new Explosion(enemy.Position + new Vector2(60, -5), 110));
            }
        }

        void KillPlayer()
        {
            _player.Alive = false;
            _deathTimer = DeathDelay;
            _explosions.Add(new Explosion(_player.Position, 140));
        }

        void RemoveOffscreen()
        {
            var screen = new Rectangle(-250, -300, RiverRiderGame.VirtualWidth + 500, RiverRiderGame.VirtualHeight + 550);
            _bullets.RemoveAll(b => !b.Active || !screen.Intersects(b.Bounds));
            _enemyBullets.RemoveAll(b => !b.Active || !screen.Intersects(b.Bounds));
            _enemies.RemoveAll(e => !e.Active || !screen.Intersects(e.Bounds));
            _clouds.RemoveAll(c => !screen.Intersects(c.Bounds));
        }

        // ------------------------------------------------------------ desenho

        public void Draw(SpriteBatch sb)
        {
            DrawBackground(sb, _assets.Background, _backgroundOffset);

            // Superfície (barcos) fica por baixo de tudo que voa.
            foreach (Enemy enemy in _enemies)
                if (enemy.IsGround)
                    enemy.Draw(sb, _assets);

            // Sombras dos aviões no chão.
            foreach (Enemy enemy in _enemies)
                enemy.DrawShadow(sb, _assets);
            if (_player.Alive)
                Enemy.DrawSprite(sb, _assets.Player, _player.Position + new Vector2(18, 26), _player.Size * 0.85f, 0f, Color.Black * 0.28f);

            foreach (Bullet bullet in _bullets)
                sb.Draw(_assets.Bullet, bullet.Bounds, Color.White);

            foreach (Enemy enemy in _enemies)
                if (!enemy.IsGround)
                    enemy.Draw(sb, _assets);

            if (_player.Alive)
                sb.Draw(_assets.Player, _player.Bounds, Color.White);

            foreach (EnemyBullet bullet in _enemyBullets)
                sb.Draw(_assets.EnemyBullet, bullet.Bounds, Color.White);

            foreach (Enemy enemy in _enemies)
                enemy.DrawHealthBar(sb, _assets.Pixel);

            foreach (Explosion explosion in _explosions)
                explosion.Draw(sb, _assets.Glow);

            foreach (Cloud cloud in _clouds)
                sb.Draw(_assets.Cloud, cloud.Bounds, Color.White * cloud.Opacity);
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
