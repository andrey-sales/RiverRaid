using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RiverRider.Gameplay;

namespace RiverRider.Tests;

/// <summary>Campo de batalha falso: o teste decide onde está o jogador e guarda os tiros.</summary>
sealed class FakeBattlefield : IBattlefield
{
    public Vector2 PlayerPosition { get; set; } = new Vector2(400, 500);
    public bool PlayerAlive { get; set; } = true;
    public float ScrollSpeed { get; set; } = 180f;
    public float BackgroundOffset { get; set; }

    public readonly List<(Vector2 Position, Vector2 Velocity)> Shots = new();

    public void FireEnemyBullet(Vector2 position, Vector2 velocity) => Shots.Add((position, velocity));
}

public class EnemyTests
{
    const float Dt = 1f / 60f;

    static void Run(Enemy enemy, IBattlefield field, float seconds)
    {
        for (float t = 0; t < seconds; t += Dt)
            enemy.Tick(Dt, field);
    }

    [Theory]
    [InlineData(typeof(EnemyPlane), 1, 10)]
    [InlineData(typeof(EnemyMissile), 1, 20)]
    [InlineData(typeof(Helicopter), 2, 15)]
    [InlineData(typeof(Interceptor), 1, 15)]
    [InlineData(typeof(Gunboat), 3, 25)]
    [InlineData(typeof(Bomber), 10, 60)]
    public void Vida_e_pontos_batem_com_a_tabela_do_README(System.Type type, int health, int points)
    {
        Enemy enemy = Create(type);

        Assert.Equal(health, enemy.MaxHealth);
        Assert.Equal(points, enemy.Points);

        for (int i = 1; i < health; i++)
            Assert.False(enemy.TakeHit(1), $"destruído cedo demais no tiro {i}");
        Assert.True(enemy.TakeHit(1));
    }

    static Enemy Create(System.Type type) => type.Name switch
    {
        nameof(EnemyPlane) => new EnemyPlane(new Vector2(400, 0), 200),
        nameof(EnemyMissile) => new EnemyMissile(new Vector2(850, 100), new Vector2(-240, 70)),
        nameof(Helicopter) => new Helicopter(new Vector2(400, 0), 0f),
        nameof(Interceptor) => new Interceptor(new Vector2(400, 0), 260),
        nameof(Gunboat) => new Gunboat(-70, 0.5f),
        nameof(Bomber) => new Bomber(new Vector2(400, -90)),
        _ => throw new System.ArgumentException(type.Name),
    };

    [Fact]
    public void Missil_cruza_da_direita_para_a_esquerda_descendo()
    {
        var missile = new EnemyMissile(new Vector2(850, 100), new Vector2(-240, 70));
        Run(missile, new FakeBattlefield(), 1f);

        Assert.True(missile.Position.X < 850 - 200);
        Assert.True(missile.Position.Y > 100 + 50);
    }

    [Fact]
    public void Helicoptero_atira_para_baixo_e_respeita_o_intervalo()
    {
        var field = new FakeBattlefield();
        var heli = new Helicopter(new Vector2(400, 100), 0f);

        Run(heli, field, 1.0f);
        Assert.Empty(field.Shots);           // primeiro tiro só depois de 1,2 s

        Run(heli, field, 0.4f);
        Assert.Single(field.Shots);
        Assert.True(field.Shots[0].Velocity.Y > 0);
        Assert.Equal(0f, field.Shots[0].Velocity.X);

        Run(heli, field, 2.3f);              // intervalo de 2,2 s
        Assert.Equal(2, field.Shots.Count);
    }

    [Fact]
    public void Helicoptero_nao_atira_com_o_jogador_morto()
    {
        var field = new FakeBattlefield { PlayerAlive = false };
        var heli = new Helicopter(new Vector2(400, 100), 0f);

        Run(heli, field, 5f);

        Assert.Empty(field.Shots);
    }

    [Theory]
    [InlineData(60f)]
    [InlineData(740f)]
    public void Helicoptero_em_zigue_zague_nao_sai_da_tela(float startX)
    {
        var heli = new Helicopter(new Vector2(startX, 0), 1f);
        var field = new FakeBattlefield();

        for (float t = 0; t < 6f; t += Dt)
        {
            heli.Tick(Dt, field);
            Assert.InRange(heli.Position.X, 50f, RiverRiderGame.VirtualWidth - 50f);
        }
    }

    [Theory]
    [InlineData(650f)]
    [InlineData(150f)]
    public void Interceptador_persegue_o_jogador_na_horizontal(float playerX)
    {
        var field = new FakeBattlefield { PlayerPosition = new Vector2(playerX, 500) };
        var interceptor = new Interceptor(new Vector2(400, 0), 260);

        Run(interceptor, field, 0.6f);

        float before = System.Math.Abs(playerX - 400);
        float after = System.Math.Abs(playerX - interceptor.Position.X);
        Assert.True(after < before, $"distância deveria diminuir: {before} -> {after}");
        Assert.True(System.Math.Sign(interceptor.Velocity.X) == System.Math.Sign(playerX - 400));
    }

    [Fact]
    public void Interceptador_para_de_perseguir_depois_de_passar_o_jogador()
    {
        var field = new FakeBattlefield { PlayerPosition = new Vector2(700, 100) };
        var interceptor = new Interceptor(new Vector2(400, 200), 260);   // já está abaixo do jogador

        Run(interceptor, field, 0.5f);

        Assert.InRange(interceptor.Velocity.X, -1f, 1f);
    }

    [Fact]
    public void Lancha_fica_sempre_dentro_do_rio()
    {
        var field = new FakeBattlefield();
        foreach (float lane in new[] { 0f, 0.5f, 1f })
        {
            var boat = new Gunboat(-70, lane);
            for (float t = 0; t < 5f; t += Dt)
            {
                field.BackgroundOffset = (field.BackgroundOffset + field.ScrollSpeed * Dt) % RiverRiderGame.VirtualHeight;
                boat.Tick(Dt, field);

                float tileY = RiverMap.ToTileY(boat.Position.Y, field.BackgroundOffset);
                Assert.InRange(boat.Position.X, RiverMap.LeftBank(tileY), RiverMap.RightBank(tileY));
            }
        }
    }

    [Fact]
    public void Lancha_mira_no_jogador()
    {
        var field = new FakeBattlefield { PlayerPosition = new Vector2(100, 550) };
        var boat = new Gunboat(200, 0.5f);

        Run(boat, field, 1.5f);

        Assert.NotEmpty(field.Shots);
        var (position, velocity) = field.Shots[0];
        Vector2 toPlayer = Vector2.Normalize(field.PlayerPosition - position);
        Assert.True(Vector2.Dot(Vector2.Normalize(velocity), toPlayer) > 0.95f, "o tiro deveria ir na direção do jogador");
    }

    [Fact]
    public void Lancha_e_unidade_de_superficie()
    {
        Assert.True(new Gunboat(0, 0.5f).IsGround);
        Assert.False(new EnemyPlane(Vector2.Zero, 100).IsGround);
    }

    [Fact]
    public void Bombardeiro_dispara_em_dupla_simetrica()
    {
        var field = new FakeBattlefield();
        var bomber = new Bomber(new Vector2(400, 100));

        Run(bomber, field, 1.05f);

        Assert.Equal(2, field.Shots.Count);
        var left = field.Shots[0];
        var right = field.Shots[1];
        Assert.True(left.Position.X < bomber.Position.X && right.Position.X > bomber.Position.X);
        Assert.Equal(-left.Velocity.X, right.Velocity.X);
        Assert.True(left.Velocity.Y > 0 && right.Velocity.Y > 0);
    }

    [Fact]
    public void Bombardeiro_fora_da_tela_ainda_nao_atira()
    {
        var field = new FakeBattlefield();
        var bomber = new Bomber(new Vector2(400, -90));

        Run(bomber, field, 1.05f);   // a 55 px/s ainda está acima do topo

        Assert.Empty(field.Shots);
    }
}
