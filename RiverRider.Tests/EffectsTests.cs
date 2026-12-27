using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RiverRider.Audio;
using RiverRider.Gameplay;
using RiverRider.Input;

namespace RiverRider.Tests;

public class EffectsTests
{
    const float Dt = 1f / 60f;

    static World NewWorld() => new World(null, new Random(1));

    static void Step(World world, InputState input, params Keys[] held)
    {
        input.Frame(held);
        world.Update(Dt, input);
    }

    static World ShootUntilHit(Enemy enemy, GameSound expected)
    {
        var world = NewWorld();
        var input = new InputState();
        enemy.Position = world.PlayerPosition - new Vector2(0, 200);
        enemy.Velocity = Vector2.Zero;
        world.AddEnemy(enemy);

        for (int i = 0; i < 40; i++)
        {
            Step(world, input, Keys.Space);
            foreach (GameSound sound in world.Sounds)
                if (sound == expected)
                    return world;
        }

        Assert.Fail("O som " + expected + " não tocou.");
        return null;
    }

    [Theory]
    [InlineData(WeaponType.Gun, GameSound.Shot)]
    [InlineData(WeaponType.Spread, GameSound.Spread)]
    [InlineData(WeaponType.Laser, GameSound.Laser)]
    [InlineData(WeaponType.Rocket, GameSound.Rocket)]
    public void Cada_arma_tem_o_seu_som(WeaponType weapon, GameSound expected)
    {
        var world = NewWorld();
        world.Player.Equip(weapon);

        Step(world, new InputState(), Keys.Space);

        Assert.Equal(new[] { expected }, world.Sounds);
    }

    [Fact]
    public void Som_do_tiro_nao_se_repete_no_quadro_seguinte()
    {
        var world = NewWorld();
        var input = new InputState();

        Step(world, input, Keys.Space);
        Step(world, input, Keys.Space);

        Assert.Empty(world.Sounds);
    }

    [Fact]
    public void Nave_abatida_por_tiro_explode_com_som_e_particulas()
    {
        var enemy = new EnemyPlane(Vector2.Zero, 0f);

        World world = ShootUntilHit(enemy, GameSound.SmallExplosion);

        Assert.False(enemy.Active);
        Assert.True(world.ParticleCount > 20);
    }

    [Fact]
    public void Nave_resistente_solta_faiscas_sem_explodir()
    {
        var enemy = new Bomber(Vector2.Zero);

        World world = ShootUntilHit(enemy, GameSound.Hit);

        Assert.True(enemy.Active);
        Assert.InRange(world.ParticleCount, 1, 12);
    }

    [Fact]
    public void Particulas_da_explosao_desaparecem()
    {
        var particles = new ParticleSystem();
        particles.ShipExplosion(Vector2.Zero, 210f, Color.Gray, Vector2.Zero);
        Assert.True(particles.Count > 0);

        for (int i = 0; i < 120; i++)
            particles.Update(Dt);

        Assert.Equal(0, particles.Count);
    }

    [Fact]
    public void Explosao_do_jogador_toca_e_o_reset_limpa_os_efeitos()
    {
        var world = NewWorld();
        world.AddEnemy(new EnemyPlane(world.PlayerPosition, 0f));

        Step(world, new InputState());

        Assert.Contains(GameSound.PlayerExplosion, world.Sounds);
        Assert.True(world.ParticleCount > 0);

        world.Reset();
        Assert.Empty(world.Sounds);
        Assert.Equal(0, world.ParticleCount);
    }
}
