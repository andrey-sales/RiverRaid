using RiverRider.Gameplay;

namespace RiverRider.Tests;

public class RiverMapTests
{
    const float H = RiverRiderGame.VirtualHeight;

    [Theory]
    [InlineData(100f, 0f, 100f)]
    [InlineData(100f, 150f, 550f)]     // negativo dá a volta
    [InlineData(-50f, 0f, 550f)]
    [InlineData(1300f, 0f, 100f)]      // mais de um ladrilho
    [InlineData(0f, 0f, 0f)]
    public void ToTileY_sempre_cai_dentro_do_ladrilho(float screenY, float offset, float expected)
    {
        float tileY = RiverMap.ToTileY(screenY, offset);

        Assert.Equal(expected, tileY, 3);
        Assert.InRange(tileY, 0f, H);
    }

    [Fact]
    public void Margens_tem_rio_largo_o_bastante_em_toda_a_altura()
    {
        for (float y = 0; y < H; y += 1f)
        {
            float left = RiverMap.LeftBank(y);
            float right = RiverMap.RightBank(y);

            Assert.True(left > 0 && right < RiverRiderGame.VirtualWidth, $"margem fora da tela em y={y}");
            Assert.True(right - left > 150f, $"rio estreito demais em y={y}: {right - left}");
        }
    }

    [Fact]
    public void Margens_emendam_no_fim_do_ladrilho()
    {
        // O fundo rola repetindo: a margem no topo tem que bater com a de baixo.
        Assert.Equal(RiverMap.LeftBank(0f), RiverMap.LeftBank(H), 2);
        Assert.Equal(RiverMap.RightBank(0f), RiverMap.RightBank(H), 2);
    }
}
