using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Enemies.Hulks;
using Robotron2084.Playfield;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Entities.Enemies.Hulks;

/// <summary>
///     Hulk walk animation (RRH11, decoded from the ROM — see
///     docs/arcade-fidelity-notes.md progress (21)): each direction block
///     walks an ABAC sequence over the nine verified hulk frames, and every
///     direction change restarts at the block's first frame (ROM HND10:
///     CLRA; STA PD4,U; OPICT = HLKLP1 + first image). The animation frame list
///     HLKLP1 at $0CF9 maps the blocks to repo frames: LEFT = 1,2,1,3 /
///     RIGHT = 7,8,7,9 / DOWN = UP = 4,5,4,6. Horizontal step length (3/4
///     arcade px) follows the animation entry (even = 3, odd = 4).
/// </summary>
public sealed class HulkAnimationTests
{
    [Fact]
    public void Hulk_WalksTheArcadeFrameSequence_AndRestartsOnEveryDirectionChange()
    {
        var playField = CreateField();
        var bounds = playField.PlayfieldWall.PlayfieldBounds;
        // Hunt the playfield centre from the right side: the first aim is
        // LEFT; re-aims (RND 1..31 steps or wall contact) flip the axis.
        IntVector2 centre = new(bounds.X + bounds.Width / 2 - 16, bounds.Y + bounds.Height / 2 - 16);
        IntVector2 spot = new(bounds.X + 120, bounds.Y + 120);
        var hulk = new Hulk(TestEntityParams.Create(new Random(19)), spot, 2, () => centre);
        playField.PlayfieldEntities.Hulks.Add(hulk);

        playField.SkipWaveStart();
        playField.Update(new GameTime()); // the first live update = the spawn aim

        // ROM state after the spawn aim: entry 0 of the aimed block.
        var lastDirection = hulk.Direction;
        var entry = 0;
        var expectedFrame = ExpectedFrame(lastDirection, 0);
        var lastPosition = hulk.Position;
        Assert.Equal(expectedFrame, hulk.AnimationFrameIndex);

        var turned = false;
        for (var i = 0; i < 400; i++)
        {
            playField.Update(new GameTime());
            Assert.True(IsFullyInside(hulk.GetBounds(), bounds), $"hulk left the playfield at update {i}");

            var moved = hulk.Position != lastPosition;
            turned = hulk.Direction != lastDirection;

            if (moved)
            {
                // A step always uses the state's direction and entry BEFORE
                // any re-aim this cycle (a post-step re-aim flips the axis,
                // so the moved direction and the new direction differ).
                var stepEntry = entry;
                var expectedMove = GetExpectedMove(lastDirection, stepEntry);
                Assert.Equal(lastPosition.X + expectedMove.X, hulk.Position.X);
                Assert.Equal(lastPosition.Y + expectedMove.Y, hulk.Position.Y);
                expectedFrame = ExpectedFrame(lastDirection, stepEntry);
                entry = (stepEntry + 1) & 3;
            }

            if (turned)
            {
                // ROM HND10: the walk restarts at the new block's first frame
                // (this wins over the step's frame when both happen in one
                // cycle — the ROM re-points OPICT at the end of HULKND).
                lastDirection = hulk.Direction;
                entry = 0;
                expectedFrame = ExpectedFrame(lastDirection, 0);
            }

            Assert.Equal(expectedFrame, hulk.AnimationFrameIndex);
            lastPosition = hulk.Position;
        }
    }

    private static PlayField CreateField()
    {
        var waveParams = new WaveParams(
            1,
            ElectrodeCount: 0,
            HulkCount: 0,
            SpheroidCount: 0,
            QuarkCount: 0);
        return new PlayFieldBuilder().WithParameters(waveParams).WithSeed(1).Build();
    }

    /// <summary>Expected frame (0-based index into HulkAnimationFrames = repo hulk N+1) per direction and entry.</summary>
    private static int ExpectedFrame(Direction8 direction, int entry)
    {
        return direction switch
        {
            Direction8.Left => new[] { 0, 1, 0, 2 }[entry],
            Direction8.Right => new[] { 6, 7, 6, 8 }[entry],
            _ => new[] { 3, 4, 3, 5 }[entry] // Down and Up share the ROM's block
        };
    }

    /// <summary>Gets how far one step moves the hulk from where it was, in port pixels.</summary>
    /// <param name="direction">The way the hulk was walking before the step.</param>
    /// <param name="entry">The animation entry it was on before the step.</param>
    private static IntVector2 GetExpectedMove(Direction8 direction, int entry)
    {
        var step = ScreenSize.ToPortPixelsFromArcadePixels(GetStepArcadePixels(direction, entry));
        return direction switch
        {
            Direction8.Left => new IntVector2(-step, 0),
            Direction8.Right => new IntVector2(step, 0),
            Direction8.Up => new IntVector2(0, -step),
            Direction8.Down => new IntVector2(0, step),
            _ => IntVector2.Zero
        };
    }

    /// <summary>Gets how long one step is: the same every time up or down, and by turns shorter and longer sideways.</summary>
    /// <param name="direction">The way the hulk was walking before the step.</param>
    /// <param name="entry">The animation entry it was on before the step.</param>
    private static int GetStepArcadePixels(Direction8 direction, int entry)
    {
        var isUpOrDown = direction is Direction8.Up or Direction8.Down;
        if (isUpOrDown)
            return 2;

        var isEvenEntry = (entry & 1) == 0;
        return isEvenEntry ? 3 : 4;
    }

    private static bool IsFullyInside(Rectangle innerBounds, Rectangle outerBounds)
    {
        return innerBounds.Left >= outerBounds.Left && innerBounds.Right <= outerBounds.Right && innerBounds.Top >= outerBounds.Top &&
               innerBounds.Bottom <= outerBounds.Bottom;
    }
}
