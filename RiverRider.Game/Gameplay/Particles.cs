using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RiverRider.Graphics;

namespace RiverRider.Gameplay
{
    public enum ParticleKind
    {
        Smoke,
        Debris,
        Fire,
        Ring,
        Spark,
    }

    public sealed class Particle
    {
        public ParticleKind Kind;
        public Vector2 Position;
        public Vector2 Velocity;
        public Vector2 StartSize;
        public Vector2 EndSize;
        public Color Color;
        public float Rotation;
        public float Spin;
        public float Drag;
        public float Duration;
        public float Age;

        public bool Finished => Age >= Duration;

        public void Update(float dt)
        {
            Age += dt;
            if (Age <= 0f)
                return;

            Position += Velocity * dt;
            Velocity *= Math.Max(0f, 1f - Drag * dt);
            Rotation += Spin * dt;
        }

        public void Draw(SpriteBatch sb, GameAssets assets)
        {
            if (Age < 0f)
                return;

            float t = MathHelper.Clamp(Age / Duration, 0f, 1f);
            Vector2 size = Vector2.Lerp(StartSize, EndSize, t);
            float fade = 1f - t;

            switch (Kind)
            {
                case ParticleKind.Smoke:
                    Enemy.DrawSprite(sb, assets.Glow, Position, size, 0f, Color * (0.75f * fade));
                    break;
                case ParticleKind.Fire:
                    Color flame = Color.Lerp(Color, new Color(190, 35, 5), t) * Math.Min(1f, fade * 1.6f);
                    flame.A = (byte)(flame.A * 0.55f);
                    Enemy.DrawSprite(sb, assets.Glow, Position, size, 0f, flame);
                    break;
                case ParticleKind.Ring:
                    Enemy.DrawSprite(sb, assets.Ring, Position, size, 0f, Color * (fade * fade));
                    break;
                case ParticleKind.Debris:
                    Enemy.DrawSprite(sb, assets.Pixel, Position, size, Rotation, Color * Math.Min(1f, fade * 2.5f));
                    break;
                default:
                    float angle = (float)Math.Atan2(Velocity.Y, Velocity.X);
                    Enemy.DrawSprite(sb, assets.Glow, Position, size, angle, Color * fade);
                    break;
            }
        }
    }

    public sealed class ParticleSystem
    {
        const int MaxParticles = 600;

        static readonly Color[] FireColors =
        {
            new Color(255, 245, 190),
            new Color(255, 200, 70),
            new Color(255, 130, 40),
        };

        readonly List<Particle> _particles = new List<Particle>();
        readonly Random _random = new Random();

        public int Count => _particles.Count;

        public void Clear() => _particles.Clear();

        public void Update(float dt)
        {
            foreach (Particle particle in _particles)
                particle.Update(dt);
            _particles.RemoveAll(p => p.Finished);
        }

        public void Draw(SpriteBatch sb, GameAssets assets, ParticleKind first, ParticleKind last)
        {
            for (ParticleKind kind = first; kind <= last; kind++)
                foreach (Particle particle in _particles)
                    if (particle.Kind == kind)
                        particle.Draw(sb, assets);
        }

        public void Sparks(Vector2 position, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                float length = Range(10f, 22f);
                Add(new Particle
                {
                    Kind = ParticleKind.Spark,
                    Position = position,
                    Velocity = Direction() * speed * Range(0.35f, 1f),
                    StartSize = new Vector2(length, 6f),
                    EndSize = new Vector2(length * 0.4f, 2f),
                    Color = FireColors[_random.Next(FireColors.Length)],
                    Drag = 2.5f,
                    Duration = Range(0.25f, 0.6f),
                });
            }
        }

        public void ShipExplosion(Vector2 position, float size, Color hull, Vector2 drift)
        {
            int amount = (int)MathHelper.Clamp(size / 6f, 8f, 34f);

            Add(new Particle
            {
                Kind = ParticleKind.Ring,
                Position = position,
                StartSize = new Vector2(size * 0.4f),
                EndSize = new Vector2(size * 2.6f),
                Color = new Color(255, 225, 160),
                Duration = 0.4f,
            });

            Sparks(position, amount * 2, 180f + size * 1.6f);

            for (int i = 0; i < amount; i++)
            {
                var piece = new Vector2(Range(4f, 6f + size * 0.07f), Range(3f, 5f + size * 0.03f));
                Add(new Particle
                {
                    Kind = ParticleKind.Debris,
                    Position = position + Direction() * size * Range(0f, 0.25f),
                    Velocity = drift * 0.5f + Direction() * Range(50f, 130f + size),
                    StartSize = piece,
                    EndSize = piece * 0.5f,
                    Color = Color.Lerp(hull, new Color(35, 35, 40), Range(0f, 0.7f)),
                    Rotation = Range(0f, MathHelper.TwoPi),
                    Spin = Range(-14f, 14f),
                    Drag = 1.6f,
                    Duration = Range(0.5f, 1.1f),
                });
            }

            for (int i = 0; i < amount; i++)
            {
                float flame = size * Range(0.6f, 1.1f);
                Add(new Particle
                {
                    Kind = ParticleKind.Fire,
                    Position = position + Direction() * size * Range(0f, 0.3f),
                    Velocity = drift * 0.3f + Direction() * Range(15f, 40f + size * 0.6f),
                    StartSize = new Vector2(flame),
                    EndSize = new Vector2(flame * 1.3f),
                    Color = FireColors[_random.Next(FireColors.Length)],
                    Drag = 2f,
                    Duration = Range(0.25f, 0.55f),
                    Age = -Range(0f, 0.08f),
                });
            }

            for (int i = 0; i < amount; i++)
            {
                float puff = size * Range(0.35f, 0.7f);
                Add(new Particle
                {
                    Kind = ParticleKind.Smoke,
                    Position = position + Direction() * size * Range(0f, 0.35f),
                    Velocity = drift * 0.3f + Direction() * Range(10f, 45f),
                    StartSize = new Vector2(puff),
                    EndSize = new Vector2(puff * 2.2f),
                    Color = Color.Lerp(new Color(30, 28, 28), new Color(95, 90, 88), Range(0f, 1f)),
                    Drag = 1f,
                    Duration = Range(0.7f, 1.3f),
                    Age = -Range(0.2f, 0.4f),
                });
            }
        }

        void Add(Particle particle)
        {
            if (_particles.Count < MaxParticles)
                _particles.Add(particle);
        }

        float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);

        Vector2 Direction()
        {
            float angle = Range(0f, MathHelper.TwoPi);
            return new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
        }
    }
}
