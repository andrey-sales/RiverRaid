using System;
using Microsoft.Xna.Framework;

namespace RiverRider.Gameplay
{
    public enum PowerUpType
    {
        Spread,
        Laser,
        Rocket,
        Shield,
        Rapid,
    }

    public sealed class PowerUp : Entity
    {
        public const float FallSpeed = 110f;
        public const float BadgeSize = 44f;

        public readonly PowerUpType Type;
        public float Age;

        readonly float _baseX;

        public PowerUp(PowerUpType type, Vector2 position)
        {
            Type = type;
            Position = position;
            _baseX = position.X;
            Velocity = new Vector2(0, FallSpeed);
            Size = new Vector2(BadgeSize, BadgeSize);
            HitboxScale = new Vector2(1f, 1f);
        }

        public override void Update(float dt)
        {
            Age += dt;
            base.Update(dt);
            Position.X = _baseX + 10f * (float)Math.Sin(Age * 3f);
        }

        public WeaponType? Weapon => WeaponOf(Type);

        public static WeaponType? WeaponOf(PowerUpType type) => type switch
        {
            PowerUpType.Spread => WeaponType.Spread,
            PowerUpType.Laser => WeaponType.Laser,
            PowerUpType.Rocket => WeaponType.Rocket,
            _ => null,
        };

        public static string Label(PowerUpType type) => type switch
        {
            PowerUpType.Shield => "ESCUDO",
            PowerUpType.Rapid => "RÁPIDO",
            _ => Weapons.Name(WeaponOf(type).Value),
        };

        public static string Letter(PowerUpType type) => type switch
        {
            PowerUpType.Spread => "T",
            PowerUpType.Laser => "L",
            PowerUpType.Rocket => "F",
            PowerUpType.Shield => "E",
            _ => "R",
        };

        public static Color Color(PowerUpType type) => type switch
        {
            PowerUpType.Shield => new Color(120, 180, 255),
            PowerUpType.Rapid => new Color(255, 220, 60),
            _ => Weapons.Color(WeaponOf(type).Value),
        };
    }

    public sealed class FloatingText
    {
        public const float Duration = 1.1f;

        public readonly string Text;
        public readonly Color Color;
        public Vector2 Position;
        public float Age;

        public FloatingText(string text, Vector2 position, Color color)
        {
            Text = text;
            Position = position;
            Color = color;
        }

        public bool Finished => Age >= Duration;

        public float Opacity => MathHelper.Clamp(1f - Age / Duration, 0f, 1f);

        public void Update(float dt)
        {
            Age += dt;
            Position.Y -= 40f * dt;
        }
    }
}
