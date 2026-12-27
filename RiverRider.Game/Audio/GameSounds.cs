using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;

namespace RiverRider.Audio
{
    public enum GameSound
    {
        Shot,
        Spread,
        Laser,
        Rocket,
        EnemyShot,
        Hit,
        SmallExplosion,
        MediumExplosion,
        LargeExplosion,
        PlayerExplosion,
        PowerUp,
        ShieldBreak,
        Select,
        GameOver,
    }

    public sealed class GameSounds
    {
        static readonly (GameSound Sound, string Asset, float Volume, float PitchRange)[] Catalog =
        {
            (GameSound.Shot, "shot", 0.22f, 0.06f),
            (GameSound.Spread, "spread", 0.26f, 0.06f),
            (GameSound.Laser, "laser", 0.2f, 0.05f),
            (GameSound.Rocket, "rocket", 0.4f, 0.08f),
            (GameSound.EnemyShot, "enemy_shot", 0.25f, 0.08f),
            (GameSound.Hit, "hit", 0.35f, 0.15f),
            (GameSound.SmallExplosion, "explosion_small", 0.55f, 0.18f),
            (GameSound.MediumExplosion, "explosion_medium", 0.65f, 0.15f),
            (GameSound.LargeExplosion, "explosion_large", 0.85f, 0.08f),
            (GameSound.PlayerExplosion, "player_explosion", 0.9f, 0f),
            (GameSound.PowerUp, "powerup", 0.4f, 0f),
            (GameSound.ShieldBreak, "shield_break", 0.6f, 0f),
            (GameSound.Select, "select", 0.35f, 0f),
            (GameSound.GameOver, "game_over", 0.45f, 0f),
        };

        readonly Dictionary<GameSound, (SoundEffect Effect, float Volume, float PitchRange)> _effects =
            new Dictionary<GameSound, (SoundEffect, float, float)>();
        readonly Random _random = new Random();

        public static GameSounds Load(ContentManager content)
        {
            var sounds = new GameSounds();
            try
            {
                foreach (var entry in Catalog)
                    sounds._effects[entry.Sound] =
                        (content.Load<SoundEffect>("Sounds/" + entry.Asset), entry.Volume, entry.PitchRange);
            }
            catch (NoAudioHardwareException)
            {
                sounds._effects.Clear();
            }

            return sounds;
        }

        public void Play(GameSound sound)
        {
            if (!_effects.TryGetValue(sound, out var entry))
                return;

            float pitch = ((float)_random.NextDouble() * 2f - 1f) * entry.PitchRange;
            entry.Effect.Play(entry.Volume, pitch, 0f);
        }

        public void Play(IReadOnlyList<GameSound> sounds)
        {
            for (int i = 0; i < sounds.Count; i++)
                Play(sounds[i]);
        }
    }
}
