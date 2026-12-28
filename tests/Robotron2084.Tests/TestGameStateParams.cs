using Robotron2084.Graphics;
using Robotron2084.Input;
using Robotron2084.Persistence;
using Robotron2084.States.Attract;
using Robotron2084.States.Models;

namespace Robotron2084.Tests;

/// <summary>
///     Builds the <see cref="GameStateParams" /> a test needs to make a game state: the shared test sprites, an empty
///     high score table, the default controls and settings, and random numbers from a fixed seed.
/// </summary>
internal static class TestGameStateParams
{
    /// <summary>The month it is in the tests: one with no Christmas extras.</summary>
    private const int OrdinaryMonth = 7;

    /// <summary>Makes what a game state is given.</summary>
    public static GameStateParams Create()
    {
        return Create(TestTextures.SharedTextureSet, OrdinaryMonth);
    }

    /// <summary>Makes what a game state is given, with some sprites and in a month of the test's choice.</summary>
    /// <param name="textureSet">The sprites.</param>
    /// <param name="month">The month, from 1 to 12.</param>
    public static GameStateParams Create(TextureSet textureSet, int month)
    {
        return new GameStateParams(textureSet, TestHighScorePages.Create(), ControlSettings.CreateDefaults(),
            new FakeInputSource(), GameSettings.CreateFactoryDefaults(), new Random(1), FakeTimeProvider.CreateForMonth(month), new DemoGameFactory(new Random(1)));
    }
}
