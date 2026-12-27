using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RiverRider.Audio;
using RiverRider.Graphics;

namespace RiverRider.Gameplay
{
    public interface IBattlefield
    {
        Vector2 PlayerPosition { get; }
        bool PlayerAlive { get; }

        float ScrollSpeed { get; }

        float BackgroundOffset { get; }

        void FireEnemyBullet(Vector2 position, Vector2 velocity);
    }

    public abstract class Enemy : Entity
    {
        const float FlashTime = 0.1f;
        static readonly Vector2 ShadowOffset = new Vector2(18, 26);

        public int Health { get; protected set; } = 1;
        public int MaxHealth { get; protected set; } = 1;
        public int Points { get; protected set; }
        public float DropChance { get; protected set; }

        public bool IsGround { get; protected set; }

        public Color HullColor { get; protected set; } = new Color(150, 155, 165);

        public GameSound ExplosionSound { get; protected set; } = GameSound.SmallExplosion;

        public float Rotation;

        protected float Age;
        float _flash;

        protected abstract Texture2D GetTexture(GameAssets assets);

        public void Tick(float dt, IBattlefield field)
        {
            Age += dt;
            if (_flash > 0f)
                _flash -= dt;

            Think(dt, field);
            Update(dt);
        }

        protected virtual void Think(float dt, IBattlefield field)
        {
        }

        public bool TakeHit(int damage)
        {
            Health -= damage;
            _flash = FlashTime;
            return Health <= 0;
        }

        protected Color Tint => _flash > 0f ? new Color(255, 110, 110) : Color.White;

        public virtual void DrawShadow(SpriteBatch sb, GameAssets assets)
        {
            if (IsGround)
                return;
            DrawSprite(sb, GetTexture(assets), Position + ShadowOffset, Size * 0.85f, Rotation, Color.Black * 0.28f);
        }

        public virtual void Draw(SpriteBatch sb, GameAssets assets)
        {
            DrawSprite(sb, GetTexture(assets), Position, Size, Rotation, Tint);
        }

        public void DrawHealthBar(SpriteBatch sb, Texture2D pixel)
        {
            if (MaxHealth <= 1 || Health >= MaxHealth || Health <= 0)
                return;

            int width = (int)Math.Max(30, Size.X * 0.6f);
            int x = (int)(Position.X - width / 2f);
            int y = Bounds.Top - 10;
            float ratio = Health / (float)MaxHealth;

            sb.Draw(pixel, new Rectangle(x - 1, y - 1, width + 2, 7), Color.Black * 0.6f);
            sb.Draw(pixel, new Rectangle(x, y, (int)(width * ratio), 5), Color.Lerp(new Color(230, 60, 50), new Color(90, 220, 90), ratio));
        }

        public static void DrawSprite(SpriteBatch sb, Texture2D texture, Vector2 center, Vector2 size, float rotation, Color color)
        {
            var origin = new Vector2(texture.Width / 2f, texture.Height / 2f);
            var scale = new Vector2(size.X / texture.Width, size.Y / texture.Height);
            sb.Draw(texture, center, null, color, rotation, origin, scale, SpriteEffects.None, 0f);
        }
    }

    public sealed class EnemyPlane : Enemy
    {
        public EnemyPlane(Vector2 position, float speed)
        {
            Position = position;
            Velocity = new Vector2(0, speed);
            Size = new Vector2(64, 72);
            HitboxScale = new Vector2(0.55f, 0.8f);
            Points = 10;
            HullColor = new Color(216, 52, 60);
            DropChance = 0.06f;
        }

        protected override Texture2D GetTexture(GameAssets assets) => assets.EnemyPlane;
    }

    public sealed class EnemyMissile : Enemy
    {
        public EnemyMissile(Vector2 position, Vector2 velocity)
        {
            Position = position;
            Velocity = velocity;
            Size = new Vector2(85, 28);
            HitboxScale = new Vector2(0.7f, 0.55f);
            Points = 20;
            HullColor = new Color(190, 195, 205);
            DropChance = 0.08f;
        }

        protected override Texture2D GetTexture(GameAssets assets) => assets.Missile;
    }

    public sealed class Helicopter : Enemy
    {
        const float FireInterval = 2.2f;
        const float BulletSpeed = 300f;

        readonly float _baseX;
        readonly float _phase;
        float _fireTimer = 1.2f;
        float _rotorAngle;

        public Helicopter(Vector2 position, float phase)
        {
            Position = position;
            _baseX = position.X;
            _phase = phase;
            Velocity = new Vector2(0, 95);
            Size = new Vector2(72, 84);
            HitboxScale = new Vector2(0.6f, 0.7f);
            Health = MaxHealth = 2;
            ExplosionSound = GameSound.MediumExplosion;
            Points = 15;
            HullColor = new Color(138, 154, 74);
            DropChance = 0.25f;
        }

        protected override Texture2D GetTexture(GameAssets assets) => assets.Helicopter;

        protected override void Think(float dt, IBattlefield field)
        {
            _rotorAngle += 22f * dt;

            float x = _baseX + 110f * (float)Math.Sin(Age * 1.8f + _phase);
            Position.X = MathHelper.Clamp(x, 50, RiverRiderGame.VirtualWidth - 50);

            _fireTimer -= dt;
            if (_fireTimer <= 0f && field.PlayerAlive && Position.Y > 20)
            {
                field.FireEnemyBullet(Position + new Vector2(0, Size.Y * 0.45f), new Vector2(0, BulletSpeed));
                _fireTimer = FireInterval;
            }
        }

        public override void Draw(SpriteBatch sb, GameAssets assets)
        {
            base.Draw(sb, assets);
            DrawSprite(sb, assets.Rotor, Position, new Vector2(96, 96), _rotorAngle, Color.White * 0.95f);
        }
    }

    public sealed class Interceptor : Enemy
    {
        const float MaxLateralSpeed = 190f;

        public Interceptor(Vector2 position, float speed)
        {
            Position = position;
            Velocity = new Vector2(0, speed);
            Size = new Vector2(56, 66);
            HitboxScale = new Vector2(0.55f, 0.75f);
            Points = 15;
            HullColor = new Color(164, 107, 255);
            DropChance = 0.12f;
        }

        protected override Texture2D GetTexture(GameAssets assets) => assets.Interceptor;

        protected override void Think(float dt, IBattlefield field)
        {
            float lateral;
            if (field.PlayerAlive && Position.Y < field.PlayerPosition.Y - 60)
            {
                float dx = field.PlayerPosition.X - Position.X;
                lateral = MathHelper.Clamp(dx * 2.2f, -MaxLateralSpeed, MaxLateralSpeed);
            }
            else
            {
                lateral = Velocity.X * (1f - Math.Min(1f, 3f * dt));
            }

            Velocity.X = MathHelper.Lerp(Velocity.X, lateral, Math.Min(1f, 6f * dt));

            Rotation = -(float)Math.Atan2(Velocity.X, Velocity.Y);
        }
    }

    public sealed class Gunboat : Enemy
    {
        const float FireInterval = 1.8f;
        const float BulletSpeed = 240f;
        const float UpstreamSpeed = 30f;

        static readonly Vector2 TurretOffset = new Vector2(0, -24);

        readonly float _lane;
        float _fireTimer = 1.4f;
        float _turretAngle = MathHelper.Pi;

        public Gunboat(float y, float lane)
        {
            Position = new Vector2(RiverRiderGame.VirtualWidth / 2f, y);
            _lane = lane;
            Size = new Vector2(48, 120);
            HitboxScale = new Vector2(0.75f, 0.6f);
            Health = MaxHealth = 3;
            ExplosionSound = GameSound.MediumExplosion;
            Points = 25;
            HullColor = new Color(179, 188, 198);
            DropChance = 0.4f;
            IsGround = true;
        }

        protected override Texture2D GetTexture(GameAssets assets) => assets.Gunboat;

        public override Rectangle Hitbox => FromCenter(Position + new Vector2(0, -12), Size * HitboxScale);

        Vector2 TurretPosition => Position + TurretOffset;

        protected override void Think(float dt, IBattlefield field)
        {
            Velocity = new Vector2(0, field.ScrollSpeed - UpstreamSpeed);

            float tileY = RiverMap.ToTileY(Position.Y, field.BackgroundOffset);
            float left = RiverMap.LeftBank(tileY) + 34;
            float right = RiverMap.RightBank(tileY) - 34;
            Position.X = MathHelper.Lerp(left, right, _lane);

            if (!field.PlayerAlive)
                return;

            Vector2 toPlayer = field.PlayerPosition - TurretPosition;
            if (toPlayer.LengthSquared() < 1f)
                return;

            float target = (float)Math.Atan2(toPlayer.Y, toPlayer.X) + MathHelper.PiOver2;
            _turretAngle = target;

            _fireTimer -= dt;
            bool onScreen = Position.Y > 0 && Position.Y < RiverRiderGame.VirtualHeight - 60;
            if (_fireTimer <= 0f && onScreen)
            {
                Vector2 direction = Vector2.Normalize(toPlayer);
                field.FireEnemyBullet(TurretPosition + direction * 16f, direction * BulletSpeed);
                _fireTimer = FireInterval;
            }
        }

        public override void Draw(SpriteBatch sb, GameAssets assets)
        {
            base.Draw(sb, assets);
            DrawSprite(sb, assets.Turret, TurretPosition, new Vector2(36, 36), _turretAngle, Tint);
        }
    }

    public sealed class Bomber : Enemy
    {
        const float FireInterval = 1.6f;
        const float BulletSpeed = 260f;

        float _fireTimer = 1.0f;

        public Bomber(Vector2 position)
        {
            Position = position;
            Velocity = new Vector2(0, 55);
            Size = new Vector2(210, 158);
            HitboxScale = new Vector2(0.8f, 0.45f);
            Health = MaxHealth = 10;
            ExplosionSound = GameSound.LargeExplosion;
            Points = 60;
            HullColor = new Color(125, 135, 117);
            DropChance = 1f;
        }

        protected override Texture2D GetTexture(GameAssets assets) => assets.Bomber;

        protected override void Think(float dt, IBattlefield field)
        {
            Velocity.X = 25f * (float)Math.Sin(Age * 0.8f);

            _fireTimer -= dt;
            if (_fireTimer <= 0f && field.PlayerAlive && Position.Y > 0)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector2 muzzle = Position + new Vector2(side * 60, 25);
                    field.FireEnemyBullet(muzzle, new Vector2(side * 40, BulletSpeed));
                }
                _fireTimer = FireInterval;
            }
        }
    }
}
