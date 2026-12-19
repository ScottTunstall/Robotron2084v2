using Microsoft.Xna.Framework;
using Robotron2084.Core.Models;
using Robotron2084.Input.Models;
using Robotron2084.Level.Models;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Level;

/// <summary>How much new memory a tick of play asks for, which the garbage collector must later clear away.</summary>
public sealed class PlayFieldAllocationTests
{
    /// <summary>
    ///     The most memory one tick of play may ask for, in bytes. It sits a little above what a tick asks for now, so that a
    ///     change which adds a new object to every tick fails here instead of passing unnoticed.
    /// </summary>
    private const long MaxBytesPerTick = 6_000;

    /// <summary>Ticks played before measuring, so that one-off setup on the first ticks is not counted.</summary>
    private const int WarmUpTicks = 120;

    /// <summary>Ticks measured.</summary>
    private const int MeasuredTicks = 1000;

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(7)]
    public void ATickOfPlay_WithThePlayerMovingAndFiring_AsksForNoMoreMemoryThanTheLimit(int wave)
    {
        var movingAndFiring = new PlayerInputState(new IntVector2(0, 1), new IntVector2(1, 0), true);
        var playField = new PlayFieldBuilder().WithParameters(new WaveParams(wave)).WithSeed(7)
            .WithInput(new FakeInputSource(movingAndFiring)).Build();
        var gameTime = new GameTime();
        for (var tick = 0; tick < WarmUpTicks; tick++)
            playField.Update(gameTime);

        var bytesBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var tick = 0; tick < MeasuredTicks; tick++)
            playField.Update(gameTime);
        var bytesPerTick = (GC.GetAllocatedBytesForCurrentThread() - bytesBefore) / MeasuredTicks;

        Assert.InRange(bytesPerTick, 0, MaxBytesPerTick);
    }
}
