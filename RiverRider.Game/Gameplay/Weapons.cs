using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RiverRider.Audio;

namespace RiverRider.Gameplay
{
    public enum WeaponType
    {
        Gun,
        Spread,
        Laser,
        Rocket,
    }

    public static class Weapons
    {
        public const float SpreadAngle = 0.24f;
        public const float LaserSpeed = 1100f;
        public const float RocketSpeed = 380f;
        public const float RocketMaxSpeed = 640f;

        public static float Cooldown(WeaponType weapon) => weapon switch
        {
            WeaponType.Spread => 0.34f,
            WeaponType.Laser => 0.16f,
            WeaponType.Rocket => 0.55f,
            _ => 0.22f,
        };

        public static string Name(WeaponType weapon) => weapon switch
        {
            WeaponType.Spread => "TRIPLO",
            WeaponType.Laser => "LASER",
            WeaponType.Rocket => "FOGUETE",
            _ => "SIMPLES",
        };

        public static Color Color(WeaponType weapon) => weapon switch
        {
            WeaponType.Spread => new Color(255, 150, 40),
            WeaponType.Laser => new Color(60, 220, 255),
            WeaponType.Rocket => new Color(255, 80, 70),
            _ => new Color(255, 230, 140),
        };

        public static GameSound Sound(WeaponType weapon) => weapon switch
        {
            WeaponType.Spread => GameSound.Spread,
            WeaponType.Laser => GameSound.Laser,
            WeaponType.Rocket => GameSound.Rocket,
            _ => GameSound.Shot,
        };

        public static void Fire(WeaponType weapon, Vector2 gun, List<Bullet> bullets)
        {
            switch (weapon)
            {
                case WeaponType.Spread:
                    foreach (float angle in new[] { -SpreadAngle, 0f, SpreadAngle })
                    {
                        var velocity = new Vector2((float)Math.Sin(angle), -(float)Math.Cos(angle)) * Bullet.Speed;
                        bullets.Add(new Bullet(gun, velocity, ProjectileKind.Bullet));
                    }
                    break;

                case WeaponType.Laser:
                    bullets.Add(new Bullet(gun - new Vector2(0, 20), new Vector2(0, -LaserSpeed), ProjectileKind.Laser));
                    break;

                case WeaponType.Rocket:
                    bullets.Add(new Bullet(gun, new Vector2(0, -RocketSpeed), ProjectileKind.Rocket));
                    break;

                default:
                    bullets.Add(new Bullet(gun));
                    break;
            }
        }
    }

    public static class WeaponSlots
    {
        public const int Count = 2;

        public static readonly Rectangle A = new Rectangle(12, 532, 168, 56);
        public static readonly Rectangle B = new Rectangle(RiverRiderGame.VirtualWidth - 12 - 168, 532, 168, 56);

        public static Rectangle Get(int slot) => slot == 0 ? A : B;

        public static string Label(int slot) => slot == 0 ? "A" : "B";

        public static string Key(int slot) => slot == 0 ? "Q" : "E";

        public static int HitTest(Vector2 point)
        {
            var p = new Point((int)point.X, (int)point.Y);
            for (int slot = 0; slot < Count; slot++)
            {
                Rectangle area = Get(slot);
                area.Inflate(8, 8);
                if (area.Contains(p))
                    return slot;
            }
            return -1;
        }
    }
}
