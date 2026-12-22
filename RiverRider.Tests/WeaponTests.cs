using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using RiverRider.Gameplay;
using RiverRider.Input;

namespace RiverRider.Tests;

public class WeaponTests
{
    const float Dt = 1f / 60f;

    static World NewWorld(int seed = 1) => new World(null, new Random(seed));

    static void Run(World world, InputState input, float seconds, params Keys[] held)
    {
        for (float t = 0; t < seconds; t += Dt)
        {
            input.Frame(held);
            world.Update(Dt, input);
        }
    }

    static void Tap(World world, InputState input, Keys key)
    {
        input.QueueKeyPress(key);
        input.Frame();
        world.Update(Dt, input);
    }

    [Fact]
    public void Partida_comeca_com_a_arma_simples_nos_dois_slots_e_A_selecionado()
    {
        var player = NewWorld().Player;

        Assert.Equal(new[] { WeaponType.Gun, WeaponType.Gun }, player.Slots);
        Assert.Equal(0, player.SelectedSlot);
    }

    [Theory]
    [InlineData(Keys.E, 1)]
    [InlineData(Keys.D2, 1)]
    [InlineData(Keys.NumPad2, 1)]
    public void Botao_B_seleciona_o_slot_B(Keys key, int expected)
    {
        var world = NewWorld();
        var input = new InputState();
        input.Frame();

        Tap(world, input, key);

        Assert.Equal(expected, world.Player.SelectedSlot);
    }

    [Theory]
    [InlineData(Keys.Q)]
    [InlineData(Keys.D1)]
    [InlineData(Keys.NumPad1)]
    public void Botao_A_volta_para_o_slot_A(Keys key)
    {
        var world = NewWorld();
        var input = new InputState();
        input.Frame();
        Tap(world, input, Keys.E);

        Tap(world, input, key);

        Assert.Equal(0, world.Player.SelectedSlot);
    }

    [Fact]
    public void Arma_nova_entra_no_lugar_da_arma_selecionada()
    {
        var world = NewWorld();
        var input = new InputState();
        input.Frame();

        Tap(world, input, Keys.E);
        world.Apply(PowerUpType.Laser);

        Assert.Equal(new[] { WeaponType.Gun, WeaponType.Laser }, world.Player.Slots);

        Tap(world, input, Keys.Q);
        world.Apply(PowerUpType.Rocket);

        Assert.Equal(new[] { WeaponType.Rocket, WeaponType.Laser }, world.Player.Slots);
    }

    [Fact]
    public void Trocar_de_slot_troca_a_arma_que_atira()
    {
        var world = NewWorld();
        var input = new InputState();
        input.Frame();
        Tap(world, input, Keys.E);
        world.Apply(PowerUpType.Spread);

        Tap(world, input, Keys.Space);
        Assert.Equal(3, world.Bullets.Count);

        Run(world, input, 0.5f);
        Tap(world, input, Keys.Q);
        int before = world.Bullets.Count;
        Tap(world, input, Keys.Space);
        Assert.Equal(before + 1, world.Bullets.Count);
    }

    [Fact]
    public void Pegar_o_power_up_voando_por_cima_equipa_a_arma()
    {
        var world = NewWorld();
        var input = new InputState();
        world.AddPowerUp(new PowerUp(PowerUpType.Rocket, world.PlayerPosition));

        Run(world, input, Dt);

        Assert.Equal(WeaponType.Rocket, world.Player.Weapon);
        Assert.Equal(WeaponType.Gun, world.Player.Slots[1]);
        Assert.Empty(world.PowerUps);
    }

    [Fact]
    public void Power_up_longe_do_jogador_nao_e_pego_e_cai_ate_sair_da_tela()
    {
        var world = NewWorld();
        var input = new InputState();
        var powerUp = new PowerUp(PowerUpType.Laser, new Vector2(60, 100));
        world.AddPowerUp(powerUp);

        Run(world, input, 1f);
        Assert.Contains(powerUp, world.PowerUps);
        Assert.True(powerUp.Position.Y > 150);

        Run(world, input, 5f);
        Assert.DoesNotContain(powerUp, world.PowerUps);
        Assert.Equal(WeaponType.Gun, world.Player.Weapon);
    }

    [Fact]
    public void Clique_no_quadro_B_do_HUD_seleciona_B()
    {
        var world = NewWorld();
        var input = new InputState();
        Point b = WeaponSlots.B.Center;
        input.MouseFrame(b.X, b.Y, leftDown: false);

        input.QueuePointerPress(new Vector2(b.X, b.Y));
        input.MouseFrame(b.X, b.Y, leftDown: false);
        world.Update(Dt, input);

        Assert.Equal(1, world.Player.SelectedSlot);
    }

    [Fact]
    public void Tocar_no_quadro_B_nao_move_nem_atira()
    {
        var world = NewWorld();
        var input = new InputState();
        Vector2 start = world.PlayerPosition;
        Vector2 b = WeaponSlots.B.Center.ToVector2();

        input.TouchFrame((b, TouchLocationState.Pressed));
        world.Update(Dt, input);
        for (int i = 0; i < 20; i++)
        {
            input.TouchFrame((b, TouchLocationState.Moved));
            world.Update(Dt, input);
        }

        Assert.Equal(1, world.Player.SelectedSlot);
        Assert.Equal(start, world.PlayerPosition);
        Assert.Empty(world.Bullets);
    }

    [Fact]
    public void Um_dedo_pilota_enquanto_outro_toca_em_A()
    {
        var world = NewWorld();
        var input = new InputState();
        Vector2 start = world.PlayerPosition;
        Vector2 a = WeaponSlots.A.Center.ToVector2();
        var finger = new Vector2(600, 300);
        input.Frame();
        Tap(world, input, Keys.E);

        input.TouchFrame((finger, TouchLocationState.Pressed));
        world.Update(Dt, input);
        input.TouchFrame((finger, TouchLocationState.Moved), (a, TouchLocationState.Pressed));
        world.Update(Dt, input);

        Assert.Equal(0, world.Player.SelectedSlot);
        Assert.True(world.PlayerPosition.X > start.X);
        Assert.NotEmpty(world.Bullets);
    }

    [Fact]
    public void Tiro_triplo_sai_em_leque_simetrico()
    {
        var bullets = new List<Bullet>();

        Weapons.Fire(WeaponType.Spread, new Vector2(400, 500), bullets);

        Assert.Equal(3, bullets.Count);
        Assert.True(bullets.All(b => b.Velocity.Y < 0));
        Assert.Equal(-bullets[0].Velocity.X, bullets[2].Velocity.X, 3);
        Assert.Equal(0f, bullets[1].Velocity.X);
        Assert.True(bullets.All(b => Math.Abs(b.Velocity.Length() - Bullet.Speed) < 0.5f));
    }

    [Fact]
    public void Laser_atravessa_e_acerta_varios_inimigos_com_um_tiro()
    {
        var world = NewWorld();
        var input = new InputState();
        input.Frame();
        world.Apply(PowerUpType.Laser);
        float x = world.PlayerPosition.X;
        var near = new EnemyPlane(new Vector2(x, 320), 0f);
        var far = new EnemyPlane(new Vector2(x, 160), 0f);
        world.AddEnemy(near);
        world.AddEnemy(far);

        Tap(world, input, Keys.Space);
        Run(world, input, 0.5f);

        Assert.False(near.Active);
        Assert.False(far.Active);
        Assert.Equal(20, world.Score);
    }

    [Fact]
    public void Laser_acerta_cada_inimigo_uma_vez_so()
    {
        var world = NewWorld();
        var input = new InputState();
        input.Frame();
        world.Apply(PowerUpType.Laser);
        var bomber = new Bomber(new Vector2(world.PlayerPosition.X, 200));
        world.AddEnemy(bomber);

        Tap(world, input, Keys.Space);
        Run(world, input, 0.4f);

        Assert.Equal(bomber.MaxHealth - 1, bomber.Health);
    }

    [Fact]
    public void Foguete_persegue_inimigo_fora_da_linha_e_tira_3_de_vida()
    {
        var world = NewWorld();
        var input = new InputState();
        input.Frame();
        world.Apply(PowerUpType.Rocket);
        var heli = new Helicopter(new Vector2(world.PlayerPosition.X + 220, 150), MathHelper.PiOver2);
        world.AddEnemy(heli);

        Tap(world, input, Keys.Space);
        Run(world, input, 1.5f);

        Assert.False(heli.Active);
        Assert.Equal(heli.Points, world.Score);
    }

    [Fact]
    public void Tiro_rapido_dobra_a_cadencia_e_acaba()
    {
        var world = NewWorld();
        var input = new InputState();
        world.Apply(PowerUpType.Rapid);

        Run(world, input, 1f, Keys.Space);
        Assert.InRange(world.Bullets.Count, 9, 10);

        Run(world, input, Player.RapidDuration);
        Assert.Equal(0f, world.Player.RapidTime);
        Assert.Equal(Weapons.Cooldown(WeaponType.Gun), world.Player.CurrentCooldown);
    }

    [Fact]
    public void Escudo_aguenta_um_tiro_e_da_um_tempo_de_protecao()
    {
        var world = NewWorld();
        var input = new InputState();
        world.Apply(PowerUpType.Shield);

        world.FireEnemyBullet(world.PlayerPosition, Vector2.Zero);
        Run(world, input, Dt);

        Assert.True(world.PlayerAlive);
        Assert.False(world.Player.Shielded);
        Assert.True(world.Player.Invulnerable);

        world.FireEnemyBullet(world.PlayerPosition, Vector2.Zero);
        Run(world, input, Dt);
        Assert.True(world.PlayerAlive);

        Run(world, input, Player.GraceDuration);
        world.FireEnemyBullet(world.PlayerPosition, Vector2.Zero);
        Run(world, input, Dt);
        Assert.False(world.PlayerAlive);
    }

    [Fact]
    public void Escudo_destroi_o_aviao_que_bate_e_conta_pontos()
    {
        var world = NewWorld();
        var input = new InputState();
        world.Apply(PowerUpType.Shield);
        var plane = new EnemyPlane(world.PlayerPosition, 0f);
        world.AddEnemy(plane);

        Run(world, input, Dt);

        Assert.True(world.PlayerAlive);
        Assert.False(plane.Active);
        Assert.Equal(plane.Points, world.Score);
    }

    [Fact]
    public void Escudo_some_sozinho_depois_do_tempo()
    {
        var world = NewWorld();
        var input = new InputState();
        world.Apply(PowerUpType.Shield);

        Run(world, input, Player.ShieldDuration - 0.5f);
        Assert.True(world.Player.Shielded);

        Run(world, input, 1f);
        Assert.False(world.Player.Shielded);
    }

    [Fact]
    public void Bombardeiro_derrubado_sempre_solta_power_up()
    {
        var world = NewWorld();
        var input = new InputState();
        world.Apply(PowerUpType.Rocket);
        var bomber = new Bomber(new Vector2(world.PlayerPosition.X, 150));
        world.AddEnemy(bomber);

        for (float t = 0; t < 4f && bomber.Active; t += Dt)
        {
            input.Frame(Keys.Space);
            world.MovePlayer(new Vector2(bomber.Position.X, 500));
            world.Update(Dt, input);
        }

        Assert.False(bomber.Active);
        Assert.NotEmpty(world.PowerUps);
    }

    [Fact]
    public void Power_up_aparece_sozinho_aos_8_segundos()
    {
        var world = NewWorld();
        var input = new InputState();

        Run(world, input, 7.9f);
        Assert.Empty(world.PowerUps);

        Run(world, input, 0.2f);
        Assert.Single(world.PowerUps);
        Assert.True(world.PowerUps[0].Position.Y < 0);
    }

    [Fact]
    public void Jogador_morto_nao_pega_power_up()
    {
        var world = NewWorld();
        var input = new InputState();
        world.FireEnemyBullet(world.PlayerPosition, Vector2.Zero);
        Run(world, input, Dt);

        world.AddPowerUp(new PowerUp(PowerUpType.Laser, world.PlayerPosition));
        Run(world, input, Dt);

        Assert.Equal(WeaponType.Gun, world.Player.Weapon);
    }

    [Fact]
    public void Reset_volta_armas_e_efeitos_ao_inicio()
    {
        var world = NewWorld();
        var input = new InputState();
        input.Frame();
        Tap(world, input, Keys.E);
        world.Apply(PowerUpType.Laser);
        world.Apply(PowerUpType.Shield);
        world.Apply(PowerUpType.Rapid);
        world.AddPowerUp(new PowerUp(PowerUpType.Spread, new Vector2(100, 100)));

        world.Reset();

        Assert.Equal(new[] { WeaponType.Gun, WeaponType.Gun }, world.Player.Slots);
        Assert.Equal(0, world.Player.SelectedSlot);
        Assert.False(world.Player.Shielded);
        Assert.Equal(0f, world.Player.RapidTime);
        Assert.Empty(world.PowerUps);
    }

    [Theory]
    [InlineData(PowerUpType.Spread, WeaponType.Spread)]
    [InlineData(PowerUpType.Laser, WeaponType.Laser)]
    [InlineData(PowerUpType.Rocket, WeaponType.Rocket)]
    public void Power_ups_de_arma_viram_a_arma_certa(PowerUpType type, WeaponType weapon)
    {
        Assert.Equal(weapon, PowerUp.WeaponOf(type));
    }

    [Theory]
    [InlineData(PowerUpType.Shield)]
    [InlineData(PowerUpType.Rapid)]
    public void Escudo_e_rapido_nao_trocam_a_arma(PowerUpType type)
    {
        var world = NewWorld();

        world.Apply(type);

        Assert.Null(PowerUp.WeaponOf(type));
        Assert.Equal(new[] { WeaponType.Gun, WeaponType.Gun }, world.Player.Slots);
    }
}
