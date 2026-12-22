using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RiverRider.Input;
using RiverRider.UI;

namespace RiverRider.Tests;

public class InputStateTests
{
    // ---------------------------------------------------------------- teclado

    [Fact]
    public void Tecla_segurada_conta_como_apertada_so_no_primeiro_quadro()
    {
        var input = new InputState();
        input.Frame();

        input.Frame(Keys.Enter);
        Assert.True(input.WasPressed(Keys.Enter));
        Assert.True(input.IsDown(Keys.Enter));

        input.Frame(Keys.Enter);
        Assert.False(input.WasPressed(Keys.Enter));
        Assert.True(input.IsDown(Keys.Enter));
    }

    [Fact]
    public void Toque_rapido_entre_dois_quadros_nao_se_perde()
    {
        // O bug: a tecla desce e sobe entre duas leituras, e nenhuma leitura a vê apertada.
        var input = new InputState();
        input.Frame();

        input.QueueKeyPress(Keys.I);   // evento KeyDown da janela
        input.Frame();                 // leitura: a tecla já foi solta

        Assert.True(input.WasPressed(Keys.I));
        Assert.False(input.IsDown(Keys.I));
    }

    [Fact]
    public void Toque_rapido_vale_por_um_quadro_so()
    {
        var input = new InputState();
        input.Frame();
        input.QueueKeyPress(Keys.P);
        input.Frame();

        input.Frame();

        Assert.False(input.WasPressed(Keys.P));
    }

    [Fact]
    public void Evento_e_leitura_da_mesma_tecla_contam_um_toque_so()
    {
        var input = new InputState();
        input.Frame();

        input.QueueKeyPress(Keys.Escape);
        input.Frame(Keys.Escape);
        Assert.True(input.WasPressed(Keys.Escape));

        input.Frame(Keys.Escape);
        Assert.False(input.WasPressed(Keys.Escape));
    }

    [Fact]
    public void Repeticao_automatica_do_sistema_com_a_tecla_segurada_nao_e_novo_toque()
    {
        // Senão, segurar Esc ficaria pausando e despausando o jogo.
        var input = new InputState();
        input.Frame();
        input.Frame(Keys.Escape);

        input.QueueKeyPress(Keys.Escape);   // repetição do teclado
        input.Frame(Keys.Escape);

        Assert.False(input.WasPressed(Keys.Escape));
    }

    [Fact]
    public void Dois_toques_rapidos_em_teclas_diferentes_no_mesmo_quadro()
    {
        var input = new InputState();
        input.Frame();

        input.QueueKeyPress(Keys.M);
        input.QueueKeyPress(Keys.Enter);
        input.Frame();

        Assert.True(input.WasAnyPressed(Keys.M));
        Assert.True(input.WasAnyPressed(Keys.Enter));
        Assert.False(input.WasAnyPressed(Keys.Escape, Keys.P));
    }

    // ---------------------------------------------------------------- mouse / toque

    [Fact]
    public void Clique_normal_do_mouse()
    {
        var input = new InputState();
        input.MouseFrame(100, 200, leftDown: false);

        input.MouseFrame(100, 200, leftDown: true);
        Assert.True(input.PointerPressed);
        Assert.Equal(new Vector2(100, 200), input.Pointer);

        input.MouseFrame(100, 200, leftDown: true);
        Assert.False(input.PointerPressed);
    }

    [Fact]
    public void Clique_rapido_entre_dois_quadros_nao_se_perde_e_usa_a_posicao_do_clique()
    {
        var input = new InputState();
        input.MouseFrame(0, 0, leftDown: false);

        input.QueuePointerPress(new Vector2(400, 300));
        input.MouseFrame(0, 0, leftDown: false);   // o botão já foi solto

        Assert.True(input.PointerPressed);
        Assert.Equal(new Vector2(400, 300), input.Pointer);

        input.MouseFrame(0, 0, leftDown: false);
        Assert.False(input.PointerPressed);
    }

    [Fact]
    public void Clique_rapido_e_convertido_para_coordenadas_virtuais()
    {
        var input = new InputState();
        input.QueuePointerPress(new Vector2(800, 600));

        // Janela com o dobro do tamanho virtual.
        input.Update(new KeyboardState(), new MouseState(),
            new Microsoft.Xna.Framework.Input.Touch.TouchCollection(new Microsoft.Xna.Framework.Input.Touch.TouchLocation[0]),
            v => v / 2f);

        Assert.Equal(new Vector2(400, 300), input.Pointer);
    }

    [Fact]
    public void Botao_do_menu_responde_a_clique_rapido()
    {
        // Reproduz o clique em "Como jogar" que era ignorado.
        var input = new InputState();
        int clicks = 0;
        var button = new Button(null, null, new Rectangle(250, 300, 300, 80), () => clicks++);
        input.MouseFrame(0, 0, leftDown: false);
        button.Update(input);

        input.QueuePointerPress(new Vector2(400, 340));
        input.MouseFrame(0, 0, leftDown: false);
        button.Update(input);

        Assert.Equal(1, clicks);
    }

    [Fact]
    public void Clique_rapido_fora_do_botao_nao_dispara()
    {
        var input = new InputState();
        int clicks = 0;
        var button = new Button(null, null, new Rectangle(250, 300, 300, 80), () => clicks++);

        input.QueuePointerPress(new Vector2(10, 10));
        input.MouseFrame(0, 0, leftDown: false);
        button.Update(input);

        Assert.Equal(0, clicks);
    }
}
