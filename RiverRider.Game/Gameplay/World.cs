using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RiverRider.Audio;
using RiverRider.Graphics;
using RiverRider.Input;

namespace RiverRider.Gameplay
{
    public sealed class World : IBattlefield
    {
        const float BackgroundSpeed = 180f;
        const float DeathDelay = 1.3f;

        const float HelicopterFrom = 10f;
        const float InterceptorFrom = 20f;
        const float GunboatFrom = 30f;
        const float FirstBomberAt = 45f;
        const float BomberInterval = 35f;

        const float FirstPowerUpAt = 8f;
        const float PowerUpInterval = 12f;
        const float RocketTurnRate = 5f;
        const float RocketAcceleration = 500f;

        static readonly (PowerUpType Type, float Weight)[] PowerUpTable =
        {
            (PowerUpType.Spread, 3f),
            (PowerUpType.Laser, 2.5f),
            (PowerUpType.Rocket, 2f),
            (PowerUpType.Shield, 2f),
            (PowerUpType.Rapid, 2.5f),
        };

        readonly GameAssets _assets;
        readonly Random _random;

        readonly List<Bullet> _bullets = new List<Bullet>();
        readonly List<EnemyBullet> _enemyBullets = new List<EnemyBullet>();
        readonly List<Enemy> _enemies = new List<Enemy>();
        readonly List<Cloud> _clouds = new List<Cloud>();
        readonly List<Explosion> _explosions = new List<Explosion>();
        readonly ParticleSystem _particles = new ParticleSystem();
        readonly List<GameSound> _sounds = new List<GameSound>();
        readonly List<PowerUp> _powerUps = new List<PowerUp>();
        readonly List<FloatingText> _texts = new List<FloatingText>();
        readonly List<(float Weight, Func<float, Enemy> Create)> _spawnTable = new List<(float, Func<float, Enemy>)>();

        Player _player;
        float _backgroundOffset;
        float _enemyTimer;
        float _cloudTimer;
        float _deathTimer;
        float _nextBomberAt;
        float _nextPowerUpAt;

        public int Score { get; private set; }

        public float Elapsed { get; private set; }

        public bool IsOver => !_player.Alive && _deathTimer <= 0f;

        public Player Player => _player;

        public Vector2 PlayerPosition => _player.Position;
        public bool PlayerAlive => _player.Alive;
        public float ScrollSpeed => BackgroundSpeed;
        public float BackgroundOffset => _backgroundOffset;

        public IReadOnlyList<GameSound> Sounds => _sounds;

        public void FireEnemyBullet(Vector2 position, Vector2 velocity)
        {
            _enemyBullets.Add(new EnemyBullet(position, velocity));
            Emit(GameSound.EnemyShot);
        }

        void Emit(GameSound sound)
        {
            if (!_sounds.Contains(sound))
                _sounds.Add(sound);
        }

        internal IReadOnlyList<Enemy> Enemies => _enemies;
        internal IReadOnlyList<Bullet> Bullets => _bullets;
        internal IReadOnlyList<EnemyBullet> EnemyBullets => _enemyBullets;
        internal int ParticleCount => _particles.Count;
        internal IReadOnlyList<PowerUp> PowerUps => _powerUps;
        internal void AddEnemy(Enemy enemy) => _enemies.Add(enemy);
        internal void AddPowerUp(PowerUp powerUp) => _powerUps.Add(powerUp);
        internal void MovePlayer(Vector2 position) => _player.Position = position;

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
            _particles.Clear();
            _sounds.Clear();
            _powerUps.Clear();
            _texts.Clear();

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
            _nextPowerUpAt = FirstPowerUpAt;
        }

        public void Update(float dt, InputState input)
        {
            _sounds.Clear();
            Elapsed += dt;
            _backgroundOffset = (_backgroundOffset + BackgroundSpeed * dt) % RiverRiderGame.VirtualHeight;

            if (_player.Alive)
                UpdatePlayer(dt, input);
            else
                _deathTimer -= dt;

            SpawnEnemies(dt);
            SpawnClouds(dt);
            SpawnTimedPowerUp();

            foreach (Bullet bullet in _bullets)
            {
                if (bullet.Homing)
                    SteerRocket(bullet, dt);
                bullet.Update(dt);
            }
            foreach (EnemyBullet bullet in _enemyBullets)
                bullet.Update(dt);
            foreach (Cloud cloud in _clouds)
                cloud.Update(dt);
            foreach (PowerUp powerUp in _powerUps)
                powerUp.Update(dt);

            foreach (Enemy enemy in _enemies)
                enemy.Tick(dt, this);

            for (int i = _explosions.Count - 1; i >= 0; i--)
            {
                _explosions[i].Update(dt);
                if (_explosions[i].Finished)
                    _explosions.RemoveAt(i);
            }

            _particles.Update(dt);

            for (int i = _texts.Count - 1; i >= 0; i--)
            {
                _texts[i].Update(dt);
                if (_texts[i].Finished)
                    _texts.RemoveAt(i);
            }

            HandleCollisions();
            RemoveOffscreen();
        }

        void UpdatePlayer(float dt, InputState input)
        {
            _player.TickTimers(dt);

            if (input.WasAnyPressed(Keys.Q, Keys.D1, Keys.NumPad1))
                _player.Select(0);
            if (input.WasAnyPressed(Keys.E, Keys.D2, Keys.NumPad2))
                _player.Select(1);
            foreach (Vector2 point in input.PressedPoints)
            {
                int slot = WeaponSlots.HitTest(point);
                if (slot >= 0)
                    _player.Select(slot);
            }

            Vector2 direction = Vector2.Zero;
            if (input.IsAnyDown(Keys.Left, Keys.A)) direction.X -= 1;
            if (input.IsAnyDown(Keys.Right, Keys.D)) direction.X += 1;
            if (input.IsAnyDown(Keys.Up, Keys.W)) direction.Y -= 1;
            if (input.IsAnyDown(Keys.Down, Keys.S)) direction.Y += 1;

            Vector2 movement = new Vector2(direction.X * Player.HorizontalSpeed, direction.Y * Player.VerticalSpeed) * dt;

            Vector2? finger = null;
            foreach (Vector2 point in input.TouchPoints)
            {
                if (WeaponSlots.HitTest(point) < 0)
                {
                    finger = point;
                    break;
                }
            }

            if (finger is Vector2 touch)
            {
                Vector2 target = touch - new Vector2(0, 70);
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
            bool wantsToFire = input.IsDown(Keys.Space) || input.WasPressed(Keys.Space) || finger != null;
            if (wantsToFire && _player.FireTimer <= 0f)
            {
                Weapons.Fire(_player.Weapon, _player.GunPosition, _bullets);
                Emit(Weapons.Sound(_player.Weapon));
                _player.FireTimer = _player.CurrentCooldown;
            }
        }

        void SteerRocket(Bullet rocket, float dt)
        {
            Enemy target = null;
            float best = float.MaxValue;
            foreach (Enemy enemy in _enemies)
            {
                if (!enemy.Active || enemy.Position.Y > rocket.Position.Y + 40 || enemy.Position.Y < -40)
                    continue;
                float distance = Vector2.DistanceSquared(enemy.Position, rocket.Position);
                if (distance < best)
                {
                    best = distance;
                    target = enemy;
                }
            }

            float speed = Math.Min(Weapons.RocketMaxSpeed, rocket.Velocity.Length() + RocketAcceleration * dt);
            Vector2 heading = rocket.Velocity.LengthSquared() > 0f ? Vector2.Normalize(rocket.Velocity) : -Vector2.UnitY;

            if (target != null)
            {
                Vector2 wanted = target.Position - rocket.Position;
                if (wanted.LengthSquared() > 1f)
                {
                    wanted.Normalize();
                    heading = Vector2.Normalize(Vector2.Lerp(heading, wanted, Math.Min(1f, RocketTurnRate * dt)));
                }
            }

            rocket.Velocity = heading * speed;
        }

        void SpawnEnemies(float dt)
        {
            if (Elapsed >= _nextBomberAt)
            {
                _nextBomberAt += BomberInterval;
                float x = 200 + (float)_random.NextDouble() * (RiverRiderGame.VirtualWidth - 400);
                _enemies.Add(new Bomber(new Vector2(x, -90)));
                _enemyTimer = Math.Max(_enemyTimer, 1.5f);
            }

            _enemyTimer -= dt;
            if (_enemyTimer > 0f)
                return;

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

        void SpawnTimedPowerUp()
        {
            if (Elapsed < _nextPowerUpAt)
                return;

            _nextPowerUpAt += PowerUpInterval;
            _powerUps.Add(new PowerUp(PickPowerUp(), new Vector2(RandomX(140), -PowerUp.BadgeSize)));
        }

        PowerUpType PickPowerUp()
        {
            float total = 0f;
            foreach (var entry in PowerUpTable)
                total += entry.Weight;

            float roll = (float)_random.NextDouble() * total;
            foreach (var entry in PowerUpTable)
            {
                roll -= entry.Weight;
                if (roll <= 0f)
                    return entry.Type;
            }

            return PowerUpTable[0].Type;
        }

        void MaybeDrop(Enemy enemy)
        {
            if (enemy.DropChance <= 0f || _random.NextDouble() >= enemy.DropChance)
                return;

            var position = new Vector2(
                MathHelper.Clamp(enemy.Position.X, 30, RiverRiderGame.VirtualWidth - 30),
                Math.Max(enemy.Position.Y, 30));
            _powerUps.Add(new PowerUp(PickPowerUp(), position));
        }

        void HandleCollisions()
        {
            foreach (Bullet bullet in _bullets)
            {
                if (!bullet.Active)
                    continue;

                foreach (Enemy enemy in _enemies)
                {
                    if (!enemy.Active || !bullet.Hitbox.Intersects(enemy.Hitbox) || !bullet.TryHit(enemy))
                        continue;

                    if (!bullet.Piercing)
                        bullet.Active = false;

                    if (enemy.TakeHit(bullet.Damage))
                        Destroy(enemy);
                    else
                    {
                        _explosions.Add(new Explosion(bullet.Position, bullet.Homing ? 50 : 26));
                        _particles.Sparks(bullet.Position, bullet.Homing ? 12 : 5, 220f);
                        Emit(GameSound.Hit);
                    }

                    if (!bullet.Piercing)
                        break;
                }
            }

            if (!_player.Alive)
                return;

            CollectPowerUps();

            foreach (Enemy enemy in _enemies)
            {
                if (enemy.Active && !enemy.IsGround && _player.Hitbox.Intersects(enemy.Hitbox))
                {
                    if (_player.Invulnerable)
                        continue;

                    if (enemy.TakeHit(3))
                        Destroy(enemy, scored: _player.Shielded);
                    HitPlayer();
                    if (!_player.Alive)
                        return;
                }
            }

            foreach (EnemyBullet bullet in _enemyBullets)
            {
                if (bullet.Active && _player.Hitbox.Intersects(bullet.Hitbox))
                {
                    bullet.Active = false;
                    if (_player.Invulnerable)
                        continue;

                    HitPlayer();
                    if (!_player.Alive)
                        return;
                }
            }
        }

        void CollectPowerUps()
        {
            foreach (PowerUp powerUp in _powerUps)
            {
                if (!powerUp.Active || !_player.Hitbox.Intersects(powerUp.Hitbox))
                    continue;

                powerUp.Active = false;
                Apply(powerUp.Type);
                Emit(GameSound.PowerUp);
                _texts.Add(new FloatingText(PowerUp.Label(powerUp.Type) + "!", powerUp.Position - new Vector2(0, 20),
                    PowerUp.Color(powerUp.Type)));
            }
        }

        internal void Apply(PowerUpType type)
        {
            if (PowerUp.WeaponOf(type) is WeaponType weapon)
            {
                _player.Equip(weapon);
                return;
            }

            if (type == PowerUpType.Shield)
                _player.ShieldTime = Player.ShieldDuration;
            else if (type == PowerUpType.Rapid)
                _player.RapidTime = Player.RapidDuration;
        }

        void HitPlayer()
        {
            if (_player.Shielded)
            {
                _player.ShieldTime = 0f;
                _player.GraceTime = Player.GraceDuration;
                _explosions.Add(new Explosion(_player.Position, 120));
                Emit(GameSound.ShieldBreak);
                return;
            }

            KillPlayer();
        }

        void Destroy(Enemy enemy, bool scored = true)
        {
            enemy.Active = false;
            if (scored)
            {
                Score += enemy.Points;
                MaybeDrop(enemy);
            }

            float blast = Math.Max(enemy.Size.X, enemy.Size.Y);
            _explosions.Add(new Explosion(enemy.Position, blast * 1.8f));
            _particles.ShipExplosion(enemy.Position, blast, enemy.HullColor, enemy.Velocity);
            Emit(enemy.ExplosionSound);

            if (enemy is Bomber)
            {
                _explosions.Add(new Explosion(enemy.Position + new Vector2(-60, 5), 130, 0.12f));
                _explosions.Add(new Explosion(enemy.Position + new Vector2(60, -5), 130, 0.26f));
            }
        }

        void KillPlayer()
        {
            _player.Alive = false;
            _deathTimer = DeathDelay;
            _explosions.Add(new Explosion(_player.Position, 160));
            _particles.ShipExplosion(_player.Position, 100f, new Color(205, 210, 220), Vector2.Zero);
            Emit(GameSound.PlayerExplosion);
        }

        void RemoveOffscreen()
        {
            var screen = new Rectangle(-250, -300, RiverRiderGame.VirtualWidth + 500, RiverRiderGame.VirtualHeight + 550);
            _bullets.RemoveAll(b => !b.Active || !screen.Intersects(b.Bounds));
            _enemyBullets.RemoveAll(b => !b.Active || !screen.Intersects(b.Bounds));
            _enemies.RemoveAll(e => !e.Active || !screen.Intersects(e.Bounds));
            _clouds.RemoveAll(c => !screen.Intersects(c.Bounds));
            _powerUps.RemoveAll(p => !p.Active || p.Position.Y > RiverRiderGame.VirtualHeight + PowerUp.BadgeSize);
        }

        public void Draw(SpriteBatch sb, PixelFont font)
        {
            DrawBackground(sb, _assets.Background, _backgroundOffset);

            foreach (Enemy enemy in _enemies)
                if (enemy.IsGround)
                    enemy.Draw(sb, _assets);

            foreach (Enemy enemy in _enemies)
                enemy.DrawShadow(sb, _assets);
            if (_player.Alive)
                Enemy.DrawSprite(sb, _assets.Player, _player.Position + new Vector2(18, 26), _player.Size * 0.85f, 0f, Color.Black * 0.28f);

            foreach (PowerUp powerUp in _powerUps)
                DrawPowerUp(sb, font, powerUp);

            foreach (Bullet bullet in _bullets)
                DrawBullet(sb, bullet);

            foreach (Enemy enemy in _enemies)
                if (!enemy.IsGround)
                    enemy.Draw(sb, _assets);

            if (_player.Alive && !(_player.Invulnerable && (int)(_player.GraceTime * 12) % 2 == 0))
                sb.Draw(_assets.Player, _player.Bounds, Color.White);

            if (_player.Alive && _player.Shielded)
                DrawShield(sb);

            foreach (EnemyBullet bullet in _enemyBullets)
                sb.Draw(_assets.EnemyBullet, bullet.Bounds, Color.White);

            foreach (Enemy enemy in _enemies)
                enemy.DrawHealthBar(sb, _assets.Pixel);

            _particles.Draw(sb, _assets, ParticleKind.Smoke, ParticleKind.Debris);
            foreach (Explosion explosion in _explosions)
                explosion.Draw(sb, _assets.Glow);
            _particles.Draw(sb, _assets, ParticleKind.Fire, ParticleKind.Spark);

            foreach (Cloud cloud in _clouds)
                sb.Draw(_assets.Cloud, cloud.Bounds, Color.White * cloud.Opacity);

            foreach (FloatingText text in _texts)
                font.DrawCentered(sb, text.Text, text.Position.X, text.Position.Y, 2, text.Color * text.Opacity);
        }

        void DrawBullet(SpriteBatch sb, Bullet bullet)
        {
            switch (bullet.Kind)
            {
                case ProjectileKind.Laser:
                    Enemy.DrawSprite(sb, _assets.Glow, bullet.Position, bullet.Size * new Vector2(3f, 1.3f), 0f,
                        Weapons.Color(WeaponType.Laser) * 0.5f);
                    sb.Draw(_assets.Laser, bullet.Bounds, Color.White);
                    break;

                case ProjectileKind.Rocket:
                    Vector2 tail = bullet.Position - Vector2.Normalize(bullet.Velocity) * bullet.Size.Y * 0.55f;
                    Enemy.DrawSprite(sb, _assets.Glow, tail, new Vector2(26, 26), 0f, new Color(255, 170, 60) * 0.8f);
                    Enemy.DrawSprite(sb, _assets.Rocket, bullet.Position, bullet.Size, bullet.Rotation, Color.White);
                    break;

                default:
                    Enemy.DrawSprite(sb, _assets.Bullet, bullet.Position, bullet.Size, bullet.Rotation, Color.White);
                    break;
            }
        }

        void DrawPowerUp(SpriteBatch sb, PixelFont font, PowerUp powerUp)
        {
            float pulse = 1f + 0.08f * (float)Math.Sin(powerUp.Age * 6f);
            DrawPowerUpBadge(sb, _assets, font, powerUp.Type, powerUp.Position, PowerUp.BadgeSize * pulse, 3);
        }

        public static void DrawPowerUpBadge(SpriteBatch sb, GameAssets assets, PixelFont font, PowerUpType type,
            Vector2 center, float size, int letterScale)
        {
            Color color = PowerUp.Color(type);
            Enemy.DrawSprite(sb, assets.Glow, center, new Vector2(size * 1.9f), 0f, color * 0.55f);
            Enemy.DrawSprite(sb, assets.PowerUp, center, new Vector2(size), 0f, color);

            var letterOffset = new Vector2(5 * letterScale / 2f, 7 * letterScale / 2f);
            font.Draw(sb, PowerUp.Letter(type), center - letterOffset, letterScale, new Color(25, 25, 35));
        }

        void DrawShield(SpriteBatch sb)
        {
            float blink = _player.ShieldTime < 2f && (int)(_player.ShieldTime * 8) % 2 == 0 ? 0.35f : 1f;
            float pulse = 1f + 0.05f * (float)Math.Sin(Elapsed * 5f);
            Enemy.DrawSprite(sb, _assets.Shield, _player.Position, new Vector2(110, 110) * pulse, 0f, Color.White * 0.9f * blink);
        }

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
