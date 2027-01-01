using Microsoft.Xna.Framework;
using Robotron2084.Graphics;
using Xunit;

namespace Robotron2084.Tests.Graphics;

/// <summary>
///     The four player laser sprites must match the ROM byte-for-byte:
///     R5 $35BE-$35DC (LLPC/ULPC/DLLPC/ULLPC), 4 bits per pixel with the high
///     nibble = the left pixel (ROM offsets 13758 3x1, 13761 1x6, 13767 3x6,
///     13785 3x6). The patterns are
///     authored at arcade-pixel dimensions, so the exact pixels are the fidelity
///     invariant.
/// </summary>
public sealed class PlayerLaserAnimationFrameTests
{
    private const int N = 6;

    [Fact]
    public void Bar_Is6x1_Solid()
    {
        var pattern = TextureFactory.BuildLaserBarPattern(Color.White);

        Assert.Equal(6, pattern.Length);
        Assert.All(pattern, pixel => Assert.Equal(Color.White, pixel));
    }

    [Fact]
    public void Column_Is2x6_LeftColumnOnly()
    {
        var pattern = TextureFactory.BuildLaserColumnPattern(Color.White);

        Assert.Equal(2 * N, pattern.Length);
        for (var row = 0; row < N; row++)
        {
            Assert.Equal(Color.White, pattern[row * 2]);
            Assert.Equal(Color.Transparent, pattern[row * 2 + 1]);
        }
    }

    [Fact]
    public void DiagonalAnti_Is6x6_TopRightToBottomLeft()
    {
        var pattern = TextureFactory.BuildLaserDiagonalAntiPattern(Color.White);

        AssertIsLitOnlyWhere((x, y) => x == N - 1 - y, pattern);
    }

    [Fact]
    public void DiagonalMain_Is6x6_TopLeftToBottomRight()
    {
        var pattern = TextureFactory.BuildLaserDiagonalMainPattern(Color.White);

        AssertIsLitOnlyWhere((x, y) => x == y, pattern);
    }

    private static void AssertIsLitOnlyWhere(Func<int, int, bool> isLit, Color[] pattern)
    {
        Assert.Equal(N * N, pattern.Length);
        for (var y = 0; y < N; y++)
            for (var x = 0; x < N; x++)
                Assert.Equal(GetColour(isLit(x, y)), pattern[y * N + x]);
    }

    private static Color GetColour(bool isLit)
    {
        return isLit ? Color.White : Color.Transparent;
    }
}
