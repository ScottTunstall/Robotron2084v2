using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.Brains;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Entities.Players;
using Robotron2084.Graphics;
using Robotron2084.Tuning;

namespace Robotron2084.States.Interlude;

/// <summary>Makes the interlude's figures: the frames each walks with, its size and how fast it animates.</summary>
internal sealed class InterludeSpriteFactory(TextureSet textureSet)
{
    private const int FamilyAnimationIntervalTicks = 10;
    private const int BrainAnimationIntervalTicks = 10;
    private const int PlayerAnimationIntervalTicks = 3;

    // How many times its normal width and height the player is drawn.
    private const int PlayerScale = 2;

    public InterludeSprite CreateBrain(WalkSequence walkSequence)
    {
        var (width, height) = CollisionSizes.BrainCollisionSize;
        return new InterludeSprite(GetBrainWalkFrames(walkSequence), ToPortSize(width, height),
            BrainAnimationIntervalTicks);
    }

    public InterludeSprite CreateFamilyMember(FamilyMemberKind kind)
    {
        var frames = kind.GetAnimationFrames(textureSet);
        var directionBlock = FamilyMember.GetDirectionBlock(Direction8.Left);
        var walkFrames = Enumerable.Range(0, FamilyMember.SubStepsPerDirection)
            .Select(step => frames[FamilyMember.GetWalkAnimationFrameIndex(directionBlock, step)])
            .ToArray();
        var (width, height) = kind.GetArcadeCollisionSize();
        return new InterludeSprite(walkFrames, ToPortSize(width, height), FamilyAnimationIntervalTicks);
    }

    public InterludeSprite CreatePlayer(WalkSequence walkSequence)
    {
        var frames = Enumerable.Range(0, Player.WalkCycleLength)
            .Select(step => textureSet.PlayerAnimationFrameTextures[
                Player.GetWalkAnimationFrameIndex(walkSequence, step)])
            .ToArray();
        var (width, height) = CollisionSizes.PlayerCollisionSize;
        return new InterludeSprite(frames, ToPortSize(width * PlayerScale, height * PlayerScale),
            PlayerAnimationIntervalTicks);
    }

    public Texture2D[] GetBrainWalkFrames(WalkSequence walkSequence)
    {
        return Enumerable.Range(0, Brain.WalkCycleLength)
            .Select(step => textureSet.BrainAnimationFrameTextures[
                Brain.GetWalkAnimationFrameIndex(walkSequence, step)])
            .ToArray();
    }

    private static Point ToPortSize(int arcadeWidth, int arcadeHeight)
    {
        return new Point(ScreenSize.ToPortPixelsFromArcadePixels(arcadeWidth),
            ScreenSize.ToPortPixelsFromArcadePixels(arcadeHeight));
    }
}
