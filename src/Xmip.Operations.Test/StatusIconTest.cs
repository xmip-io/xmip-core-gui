using System.Buffers.Binary;

namespace Xmip.Operations.Test;

/// <summary>Four clear status lights, with the icon's background kept transparent.</summary>
public sealed class StatusIconTest
{
    [Theory]
    [InlineData("green", "green")]
    [InlineData("blue", "green")]
    [InlineData("slate", "yellow")]
    [InlineData("yellow", "yellow")]
    [InlineData("burnt", "orange")]
    [InlineData("orange", "orange")]
    [InlineData("red", "red")]
    [InlineData("none", "yellow")]
    public void RuntimePaintNamesUseFourLightsAndMissingHealthIsCaution(string paint, string light)
    {
        Assert.Equal(light, StatusLight.Of(paint).Name);
    }

    [Fact]
    public void EveryLightHasAnOpaqueColoredCenterAndTransparentSurroundings()
    {
        byte[] mark = new byte[64 * 64 * 4];
        int original = ((4 * 64) + 4) * 4;
        mark[original] = 17;
        mark[original + 3] = 255;
        foreach (StatusLight light in StatusLight.All)
        {
            byte[] ico = StatusIcon.Draw(mark, light.Red, light.Green, light.Blue);
            Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(2)));
            Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4)));
            Assert.Equal(64, ico[6]);
            Assert.Equal(64, ico[7]);
            Assert.Equal(22, BinaryPrimitives.ReadInt32LittleEndian(ico.AsSpan(18)));
            // ICO's DIB pixels are bottom-up BGRA, after its directory and header.
            int center = 62 + ((((63 - 48) * 64) + 48) * 4);
            Assert.Equal(new byte[] { light.Blue, light.Green, light.Red, 255 },
                ico.AsSpan(center, 4).ToArray());
            int corner = 62 + (63 * 64 * 4);
            Assert.Equal(new byte[4], ico.AsSpan(corner, 4).ToArray());
            int glyph = 62 + ((((63 - 18) * 64) + 18) * 4);
            Assert.Equal(new byte[] { 255, 255, 255, 255 }, ico.AsSpan(glyph, 4).ToArray());
        }
    }
}
