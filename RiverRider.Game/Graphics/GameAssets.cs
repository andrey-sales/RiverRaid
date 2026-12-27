using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace RiverRider.Graphics
{
    public sealed class GameAssets
    {
        public Texture2D Background { get; private set; }
        public Texture2D MenuBackground { get; private set; }
        public Texture2D Player { get; private set; }
        public Texture2D EnemyPlane { get; private set; }
        public Texture2D Missile { get; private set; }
        public Texture2D Bullet { get; private set; }
        public Texture2D Cloud { get; private set; }
        public Texture2D Helicopter { get; private set; }
        public Texture2D Rotor { get; private set; }
        public Texture2D Interceptor { get; private set; }
        public Texture2D Gunboat { get; private set; }
        public Texture2D Turret { get; private set; }
        public Texture2D Bomber { get; private set; }
        public Texture2D EnemyBullet { get; private set; }
        public Texture2D Laser { get; private set; }
        public Texture2D Rocket { get; private set; }
        public Texture2D PowerUp { get; private set; }
        public Texture2D Shield { get; private set; }

        public Texture2D ButtonPlay { get; private set; }
        public Texture2D ButtonPlayHover { get; private set; }
        public Texture2D ButtonHelp { get; private set; }
        public Texture2D ButtonHelpHover { get; private set; }
        public Texture2D ButtonExit { get; private set; }
        public Texture2D ButtonExitHover { get; private set; }

        public Texture2D Pixel { get; private set; }

        public Texture2D Glow { get; private set; }

        public Texture2D Ring { get; private set; }

        public static GameAssets Load(ContentManager content, GraphicsDevice device)
        {
            var a = new GameAssets
            {
                Background = content.Load<Texture2D>("Textures/background"),
                MenuBackground = content.Load<Texture2D>("Textures/menu"),
                Player = content.Load<Texture2D>("Textures/player"),
                EnemyPlane = content.Load<Texture2D>("Textures/enemy_plane"),
                Missile = content.Load<Texture2D>("Textures/missile"),
                Bullet = content.Load<Texture2D>("Textures/bullet"),
                Cloud = content.Load<Texture2D>("Textures/cloud"),
                Helicopter = content.Load<Texture2D>("Textures/helicopter"),
                Rotor = content.Load<Texture2D>("Textures/rotor"),
                Interceptor = content.Load<Texture2D>("Textures/interceptor"),
                Gunboat = content.Load<Texture2D>("Textures/gunboat"),
                Turret = content.Load<Texture2D>("Textures/turret"),
                Bomber = content.Load<Texture2D>("Textures/bomber"),
                EnemyBullet = content.Load<Texture2D>("Textures/enemy_bullet"),
                Laser = content.Load<Texture2D>("Textures/laser"),
                Rocket = content.Load<Texture2D>("Textures/rocket"),
                PowerUp = content.Load<Texture2D>("Textures/powerup"),
                Shield = content.Load<Texture2D>("Textures/shield"),
                ButtonPlay = content.Load<Texture2D>("Textures/btn_play"),
                ButtonPlayHover = content.Load<Texture2D>("Textures/btn_play_hover"),
                ButtonHelp = content.Load<Texture2D>("Textures/btn_help"),
                ButtonHelpHover = content.Load<Texture2D>("Textures/btn_help_hover"),
                ButtonExit = content.Load<Texture2D>("Textures/btn_exit"),
                ButtonExitHover = content.Load<Texture2D>("Textures/btn_exit_hover"),
            };

            a.Pixel = new Texture2D(device, 1, 1);
            a.Pixel.SetData(new[] { Color.White });

            a.Glow = CreateRadial(device, 64, d => (1f - d) * (1f - d));
            a.Ring = CreateRadial(device, 128, d => Math.Max(0f, 1f - Math.Abs(d - 0.86f) / 0.13f));
            return a;
        }

        static Texture2D CreateRadial(GraphicsDevice device, int size, Func<float, float> profile)
        {
            var data = new Color[size * size];
            float radius = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - radius) / radius;
                    float dy = (y + 0.5f - radius) / radius;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    float alpha = MathHelper.Clamp(profile(Math.Min(d, 1f)), 0f, 1f);
                    data[y * size + x] = new Color(alpha, alpha, alpha, alpha);
                }
            }

            var texture = new Texture2D(device, size, size);
            texture.SetData(data);
            return texture;
        }
    }
}
