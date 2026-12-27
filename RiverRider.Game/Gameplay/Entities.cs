using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RiverRider.Gameplay
{
    public abstract class Entity
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public Vector2 Size;
        public bool Active = true;

        protected Vector2 HitboxScale = new Vector2(0.8f, 0.8f);

        public Rectangle Bounds => FromCenter(Position, Size);

        public virtual Rectangle Hitbox => FromCenter(Position, Size * HitboxScale);

        public virtual void Update(float dt)
        {
            Position += Velocity * dt;
        }

        protected static Rectangle FromCenter(Vector2 center, Vector2 size) =>
            new Rectangle((int)(center.X - size.X / 2f), (int)(center.Y - size.Y / 2f), (int)size.X, (int)size.Y);
    }

    public sealed class Player : Entity
    {
        public const float HorizontalSpeed = 320f;
        public const float VerticalSpeed = 220f;
        public const float FireCooldown = 0.22f;
        public const float ShieldDuration = 10f;
        public const float RapidDuration = 8f;
        public const float RapidFactor = 0.5f;
        public const float GraceDuration = 1.2f;

        public bool Alive = true;
        public float FireTimer;

        public readonly WeaponType[] Slots = { WeaponType.Gun, WeaponType.Gun };
        public int SelectedSlot;

        public float ShieldTime;
        public float RapidTime;
        public float GraceTime;

        public Player()
        {
            Size = new Vector2(64, 72);
            HitboxScale = new Vector2(0.55f, 0.8f);
        }

        public Vector2 GunPosition => Position - new Vector2(0, Size.Y / 2f);

        public WeaponType Weapon => Slots[SelectedSlot];

        public bool Shielded => ShieldTime > 0f;

        public bool Invulnerable => GraceTime > 0f;

        public float CurrentCooldown => Weapons.Cooldown(Weapon) * (RapidTime > 0f ? RapidFactor : 1f);

        public void Equip(WeaponType weapon) => Slots[SelectedSlot] = weapon;

        public void Select(int slot)
        {
            if (slot >= 0 && slot < Slots.Length)
                SelectedSlot = slot;
        }

        public void TickTimers(float dt)
        {
            ShieldTime = Math.Max(0f, ShieldTime - dt);
            RapidTime = Math.Max(0f, RapidTime - dt);
            GraceTime = Math.Max(0f, GraceTime - dt);
        }
    }

    public enum ProjectileKind
    {
        Bullet,
        Laser,
        Rocket,
    }

    public sealed class Bullet : Entity
    {
        public const float Speed = 640f;

        public readonly ProjectileKind Kind;
        public readonly int Damage;

        readonly HashSet<Enemy> _hits = new HashSet<Enemy>();

        public Bullet(Vector2 position) : this(position, new Vector2(0, -Speed), ProjectileKind.Bullet)
        {
        }

        public Bullet(Vector2 position, Vector2 velocity, ProjectileKind kind)
        {
            Position = position;
            Velocity = velocity;
            Kind = kind;
            HitboxScale = new Vector2(1f, 1f);

            switch (kind)
            {
                case ProjectileKind.Laser:
                    Size = new Vector2(10, 60);
                    Damage = 1;
                    break;
                case ProjectileKind.Rocket:
                    Size = new Vector2(16, 40);
                    HitboxScale = new Vector2(0.9f, 0.8f);
                    Damage = 3;
                    break;
                default:
                    Size = new Vector2(12, 32);
                    Damage = 1;
                    break;
            }
        }

        public bool Piercing => Kind == ProjectileKind.Laser;

        public bool Homing => Kind == ProjectileKind.Rocket;

        public float Rotation => (float)Math.Atan2(Velocity.X, -Velocity.Y);

        public bool TryHit(Enemy enemy) => !Piercing || _hits.Add(enemy);
    }

    public sealed class EnemyBullet : Entity
    {
        public EnemyBullet(Vector2 position, Vector2 velocity)
        {
            Position = position;
            Velocity = velocity;
            Size = new Vector2(16, 16);
            HitboxScale = new Vector2(0.6f, 0.6f);
        }
    }

    public sealed class Cloud : Entity
    {
        public readonly float Opacity;

        public Cloud(Vector2 position, float size, float speed, float opacity)
        {
            Position = position;
            Size = new Vector2(size, size);
            Velocity = new Vector2(0, speed);
            Opacity = opacity;
        }
    }

    public sealed class Explosion
    {
        public const float Duration = 0.45f;

        public Vector2 Position;
        public float MaxSize;
        public float Age;

        public bool Finished => Age >= Duration;

        public Explosion(Vector2 position, float maxSize, float delay = 0f)
        {
            Age = -delay;
            Position = position;
            MaxSize = maxSize;
        }

        public void Update(float dt) => Age += dt;

        public void Draw(SpriteBatch sb, Texture2D glow)
        {
            if (Age < 0f)
                return;

            float t = MathHelper.Clamp(Age / Duration, 0f, 1f);
            float size = MathHelper.Lerp(MaxSize * 0.3f, MaxSize, t);
            float fade = 1f - t;

            Color outer = Color.Lerp(new Color(255, 200, 60), new Color(200, 40, 0), t) * fade;
            Color inner = Color.White * (fade * fade);

            DrawCentered(sb, glow, Position, size, outer);
            DrawCentered(sb, glow, Position, size * 0.5f, inner);
        }

        static void DrawCentered(SpriteBatch sb, Texture2D texture, Vector2 center, float size, Color color)
        {
            var rect = new Rectangle((int)(center.X - size / 2f), (int)(center.Y - size / 2f), (int)size, (int)size);
            sb.Draw(texture, rect, color);
        }
    }
}
