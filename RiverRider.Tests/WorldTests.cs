using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RiverRider.Gameplay;
using RiverRider.Input;

namespace RiverRider.Tests;

public class WorldTests
{
    const float Dt = 1f / 60f;

    // Texturas só são usadas no Draw, então o mundo roda sem elas.
    static World NewWorld(int seed = 1) => new World(null, new Random(seed));

    static void Run(World world, InputState input, float seconds, params Keys[] held)
    {
        for (float t = 0; t < seconds; t += Dt)
        {
            input.Frame(held);
            world.Update(Dt, input);
        }
    }

    [Fact]
    public void Partida_nova_comeca_zerada_e_com_o_jogador_vivo()
    {
        var world = NewWorld();

        Assert.Equal(0, world.Score);
        Assert.Equal(0f, world.Elapsed);
        Assert.True(world.PlayerAlive);
        Assert.False(world.IsOver);
        Assert.Empty(world.Enemies);
    }

    [Fact]
    public void Reset_limpa_uma_partida_em_andamento()
    {
        var world = NewWorld();
        var input = new InputState();
        Run(world, input, 5f, Keys.Space);

        world.Reset();

        Assert.Equal(0, world.Score);
        Assert.Equal(0f, world.Elapsed);
        Assert.True(world.PlayerAlive);
        Assert.Empty(world.Enemies);
        Assert.Empty(world.Bullets);
        Assert.Empty(world.EnemyBullets);
    }

    [Fact]
    public void Segurar_espaco_atira_respeitando_a_cadencia()
    {
        var world = NewWorld();
        var input = new InputState();

        Run(world, input, 1f, Keys.Space);

        // Um tiro a cada 0,22 s: em 1 s saem 5 (0; 0,22; 0,44; 0,66; 0,88).
        Assert.Equal(5, world.Bullets.Count);
    }

    [Fact]
    public void Toque_rapido_no_espaco_atira()
    {
        var world = NewWorld();
        var input = new InputState();
        input.Frame();

        input.QueueKeyPress(Keys.Space);   // apertou e soltou entre dois quadros
        input.Frame();
        world.Update(Dt, input);

        Assert.Single(world.Bullets);
    }

    [Fact]
    public void Setas_movem_o_jogador_e_ele_nao_sai_da_tela()
    {
        var world = NewWorld();
        var input = new InputState();
        Vector2 start = world.PlayerPosition;

        Run(world, input, 0.25f, Keys.Left);
        Assert.True(world.PlayerPosition.X < start.X);

        Run(world, input, 5f, Keys.Left, Keys.Up);
        Assert.InRange(world.PlayerPosition.X, 0f, 100f);
        Assert.True(world.PlayerPosition.X > 0f);
        Assert.True(world.PlayerPosition.Y >= 40f, "o HUD de pontos fica nos primeiros 40 px");
    }

    [Fact]
    public void Tiro_derruba_caca_e_soma_10_pontos()
    {
        var world = NewWorld();
        var input = new InputState();
        var plane = new EnemyPlane(new Vector2(world.PlayerPosition.X, 200), 0f);
        world.AddEnemy(plane);

        Run(world, input, 0.5f, Keys.Space);   // antes do primeiro inimigo sorteado (1 s)

        Assert.False(plane.Active);
        Assert.Equal(10, world.Score);
        Assert.DoesNotContain(plane, world.Enemies);
    }

    [Fact]
    public void Acerto_que_nao_derruba_nao_da_pontos()
    {
        var world = NewWorld();
        var input = new InputState();
        var bomber = new Bomber(new Vector2(world.PlayerPosition.X, 150));
        world.AddEnemy(bomber);

        Run(world, input, 0.6f, Keys.Space);

        Assert.InRange(bomber.Health, 1, bomber.MaxHealth - 1);   // levou tiro, mas está de pé
        Assert.True(bomber.Active);
        Assert.Equal(0, world.Score);
    }

    [Fact]
    public void Bombardeiro_derrubado_da_60_pontos()
    {
        var world = NewWorld();
        var input = new InputState();
        var bomber = new Bomber(new Vector2(world.PlayerPosition.X, 150));
        world.AddEnemy(bomber);

        // 10 de vida a um tiro a cada 0,22 s. O bombardeiro também atira, então o jogador
        // fica fora da linha dos tiros dele (que saem a 60 px do centro e abrem para os lados).
        for (float t = 0; t < 3f && bomber.Active; t += Dt)
        {
            input.Frame(Keys.Space);
            world.MovePlayer(new Vector2(bomber.Position.X, 500));
            world.Update(Dt, input);
        }

        Assert.False(bomber.Active);
        Assert.True(world.PlayerAlive);
        Assert.Equal(60, world.Score);
    }

    [Fact]
    public void Batida_em_aviao_mata_o_jogador_e_a_partida_acaba_depois_da_explosao()
    {
        var world = NewWorld();
        var input = new InputState();
        world.AddEnemy(new EnemyPlane(world.PlayerPosition, 0f));

        Run(world, input, Dt);

        Assert.False(world.PlayerAlive);
        Assert.False(world.IsOver);        // ainda mostrando a explosão
        Assert.Equal(0, world.Score);      // batida não dá pontos

        Run(world, input, 1.4f);
        Assert.True(world.IsOver);
    }

    [Fact]
    public void Aviao_passa_por_cima_da_lancha_sem_bater()
    {
        var world = NewWorld();
        var input = new InputState();
        var boat = new Gunboat(300, 0.5f);
        world.AddEnemy(boat);
        Run(world, input, Dt);             // a lancha se posiciona no rio

        world.MovePlayer(boat.Position);
        Run(world, input, 0.2f);           // antes do primeiro tiro dela (1,4 s)

        Assert.True(world.PlayerAlive);
        Assert.True(boat.Active);
    }

    [Fact]
    public void Tiro_inimigo_mata_o_jogador()
    {
        var world = NewWorld();
        var input = new InputState();
        world.FireEnemyBullet(world.PlayerPosition, Vector2.Zero);

        Run(world, input, Dt);

        Assert.False(world.PlayerAlive);
    }

    [Fact]
    public void Jogador_morto_nao_atira()
    {
        var world = NewWorld();
        var input = new InputState();
        world.FireEnemyBullet(world.PlayerPosition, Vector2.Zero);
        Run(world, input, Dt);

        Run(world, input, 1f, Keys.Space);

        Assert.Empty(world.Bullets);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Inimigos_novos_so_aparecem_no_tempo_certo(int seed)
    {
        var world = NewWorld(seed);
        var input = new InputState();
        var firstSeen = new System.Collections.Generic.Dictionary<Type, float>();

        while (world.Elapsed < 70f)
        {
            input.Frame();
            world.Update(Dt, input);
            foreach (Enemy enemy in world.Enemies)
                firstSeen.TryAdd(enemy.GetType(), world.Elapsed);
        }

        Assert.True(firstSeen[typeof(EnemyPlane)] < 10f);
        Assert.True(firstSeen[typeof(EnemyMissile)] < 10f);
        Assert.InRange(firstSeen[typeof(Helicopter)], 10f, 70f);
        Assert.InRange(firstSeen[typeof(Interceptor)], 20f, 70f);
        Assert.InRange(firstSeen[typeof(Gunboat)], 30f, 70f);
        Assert.InRange(firstSeen[typeof(Bomber)], 45f, 45.1f);
    }

    [Fact]
    public void Inimigos_que_saem_da_tela_sao_removidos()
    {
        var world = NewWorld();
        var input = new InputState();
        var plane = new EnemyPlane(new Vector2(50, 500), 400f);
        world.AddEnemy(plane);

        Run(world, input, 1.5f);           // desce 600 px: passa do limite de baixo

        Assert.DoesNotContain(plane, world.Enemies);
    }

    [Fact]
    public void Quadro_longo_nao_quebra_o_mundo()
    {
        // O jogo limita dt a 1/20 s, mas o mundo não deve explodir nem com um quadro grande.
        var world = NewWorld();
        var input = new InputState();
        input.Frame();

        for (int i = 0; i < 200; i++)
            world.Update(0.05f, input);

        Assert.InRange(world.Elapsed, 9.99f, 10.01f);
        Assert.All(world.Enemies, e => Assert.False(float.IsNaN(e.Position.X) || float.IsNaN(e.Position.Y)));
    }
}
