using System.Collections.Immutable;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Entities;
using Robotron2084.Entities.FamilyMembers;
using Robotron2084.Graphics;

namespace Robotron2084.States.Interlude;

/// <summary>
///     The interlude's action: the family flees left from the brains, then the brains flee right from the players.
/// </summary>
internal sealed class InterludeScene
{
    private const int BrainCount = 3;
    private const int EntryStepPixels = 1;

    /// <summary>The family members who flee, in the order they are made.</summary>
    private static readonly ImmutableArray<FamilyMemberKind> FleeingFamilyMemberKinds =
        [FamilyMemberKind.Mikey, FamilyMemberKind.Mommy, FamilyMemberKind.Daddy];

    private readonly InterludeSprite[] _brains;
    private readonly InterludeSprite[] _family;
    private readonly IInterludePacingStrategy _interludePacingStrategy;
    private readonly InterludeSprite[] _players;
    private readonly InterludeSpriteFactory _spriteFactory;

    /// <summary>Makes the figures, set out for the flight.</summary>
    /// <param name="spriteFactory">Makes the figures.</param>
    /// <param name="playerCount">How many players give chase.</param>
    /// <param name="createPacingStrategy">Makes the pacing strategy, given how far the flight and the chase travel.</param>
    public InterludeScene(InterludeSpriteFactory spriteFactory, int playerCount,
        Func<int, int, IInterludePacingStrategy> createPacingStrategy)
    {
        _spriteFactory = spriteFactory;
        _family = FleeingFamilyMemberKinds
            .Select(spriteFactory.CreateFamilyMember)
            .ToArray();
        _brains = Enumerable.Range(0, BrainCount)
            .Select(_ => spriteFactory.CreateBrain(WalkSequence.Left))
            .ToArray();
        _players = Enumerable.Range(0, playerCount)
            .Select(_ => spriteFactory.CreatePlayer(WalkSequence.Right))
            .ToArray();

        InterludeFormation.ArrangeForFlight(_family, _brains, _players);
        _interludePacingStrategy = createPacingStrategy(_family.Concat(_brains).Max(sprite => sprite.Bounds.Right),
            InterludeFormation.GetChaseDistance(_brains, _players));
    }

    public IReadOnlyList<Rectangle> BrainSpriteBounds => GetBounds(_brains);

    public IReadOnlyList<Rectangle> FamilySpriteBounds => GetBounds(_family);

    public bool IsBrainChasePhase { get; private set; }

    public IReadOnlyList<Rectangle> PlayerSpriteBounds => GetBounds(_players);

    public void Draw(SpriteBatch spriteBatch, BlitterDraw blitterDraw)
    {
        // The render target clips sprites that run beyond the canvas; this screen has no wall.
        foreach (var sprite in _family.Concat(_brains))
            blitterDraw.DrawSprite(spriteBatch, sprite.Frame, sprite.Bounds, Color.White);

        // The player is stretched to fill its box, which is bigger than its animation frame.
        foreach (var sprite in _players)
            blitterDraw.DrawSpriteStretched(spriteBatch, sprite.Frame, sprite.Bounds, Color.White);
    }

    /// <summary>Moves the fleeing formation one pixel on, so that its leader can be seen.</summary>
    public void Enter()
    {
        Walk(_family.Concat(_brains), -EntryStepPixels);
        _interludePacingStrategy.CoverEntryStep(EntryStepPixels);
    }

    /// <summary>Moves the action on by a tick.</summary>
    /// <returns>True once the chase is over.</returns>
    public bool Update()
    {
        if (IsBrainChasePhase)
            return UpdateChase();

        UpdateFlight();
        return false;
    }

    private static Rectangle[] GetBounds(InterludeSprite[] sprites)
    {
        return sprites.Select(sprite => sprite.Bounds).ToArray();
    }

    private static void Walk(IEnumerable<InterludeSprite> sprites, int dx)
    {
        foreach (var sprite in sprites)
            sprite.Walk(dx);
    }

    private void StartChase()
    {
        IsBrainChasePhase = true;
        InterludeFormation.ArrangeForChase(_brains, _players);

        var brainFrames = _spriteFactory.GetBrainWalkFrames(WalkSequence.Right);
        foreach (var brain in _brains)
            brain.RestartWalk(brainFrames);
        foreach (var player in _players)
            player.RestartWalk();

        _interludePacingStrategy.StartChasePhase();
    }

    private bool UpdateChase()
    {
        Walk(_brains.Concat(_players), _interludePacingStrategy.TakeStep());

        return _interludePacingStrategy.HasPhaseEnded(_players.All(sprite => sprite.Bounds.Left >= ScreenSize.Width));
    }

    private void UpdateFlight()
    {
        var fleeing = _family.Concat(_brains).ToArray();
        Walk(fleeing, -_interludePacingStrategy.TakeStep());

        if (_interludePacingStrategy.HasPhaseEnded(fleeing.All(sprite => sprite.Bounds.Right <= 0)))
            StartChase();
    }
}
