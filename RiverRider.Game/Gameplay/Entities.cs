using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RiverRider.Gameplay
{
    /// <summary>
    /// Base de tudo que se move na tela. Substitui as threads do jogo original:
    /// o movimento agora acontece em Update, proporcional ao tempo do quadro.
    /// </summary>
    public abstract class Entity
    {
        /// <summary>Centro do objeto, em coordenadas virtuais.</summary>
        public Vector2 Position;
        public Vector2 Velocity;
        public Vector2 Size;
        public bool Active = true;

        /// <summary>Fração do tamanho usada na colisão (sprites têm bordas transparentes).</summary>
        protected Vector2 HitboxScale = new Vector2(0.8f, 0.8f);

        public Rectangle Bounds => FromCenter(Position, Size);

        public Rectangle Hitbox => FromCenter(Position, Size * HitboxScale);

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

        public bool Alive = true;
        public float FireTimer;

        public Player()
        {
            // Sprite 128x144.
            Size = new Vector2(64, 72);
            HitboxScale = new Vector2(0.55f, 0.8f);
        }

        public Vector2 GunPosition => Position - new Vector2(0, Size.Y / 2f);
    }

    public sealed class Bullet : Entity
    {
        public const float Speed = 640f;

        public Bullet(Vector2 position)
        {
            Position = position;
            Velocity = new Vector2(0, -Speed);
            // Sprite 24x64.
            Size = new Vector2(12, 32);
            HitboxScale = new Vector2(1f, 1f);
        }
    }

    public enum EnemyKind
    {
        /// <summary>Avião inimigo: desce reto e rápido.</summary>
        Plane,

        /// <summary>Míssil: entra pela direita e cruza a tela na diagonal.</summary>
        Missile,
    }

    public sealed class Enemy : Entity
    {
        public readonly EnemyKind Kind;

        public Enemy(EnemyKind kind, Vector2 position, Vector2 velocity)
        {
            Kind = kind;
            Position = position;
            Velocity = velocity;

            if (kind == EnemyKind.Plane)
            {
                // Sprite 128x144.
                Size = new Vector2(64, 72);
                HitboxScale = new Vector2(0.55f, 0.8f);
            }
            else
            {
                // Sprite 170x56 (inclui a chama do motor à direita).
                Size = new Vector2(85, 28);
                HitboxScale = new Vector2(0.7f, 0.55f);
            }
        }

        public int Points => Kind == EnemyKind.Plane ? 10 : 20;
    }

    /// <summary>Nuvem decorativa que passa por cima de tudo, sem colisão.</summary>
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

    /// <summary>Explosão simples: um brilho que cresce e some.</summary>
    public sealed class Explosion
    {
        public const float Duration = 0.45f;

        public Vector2 Position;
        public float MaxSize;
        public float Age;

        public bool Finished => Age >= Duration;

        public Explosion(Vector2 position, float maxSize)
        {
            Position = position;
            MaxSize = maxSize;
        }

        public void Update(float dt) => Age += dt;

        public void Draw(SpriteBatch sb, Texture2D glow)
        {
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
