using Robotron2084.Input;
using Robotron2084.Level;
using Robotron2084.Persistence;
using Robotron2084.States.Models;

namespace Robotron2084.Tests;

/// <summary>
///     Builds the <see cref="GameStateParams" /> a test needs to make a game state: the shared test sprites, an empty
///     high score table, the default controls and settings, and random numbers from a fixed seed.
/// </summary>
internal static class TestGameStateParams
{
    /// <summary>Makes what a game state is given.</summary>
    public static GameStateParams Create()
    {
        return new GameStateParams(TestTextures.SharedTextureSet, TestHighScorePages.Create(), ControlSettings.CreateDefaults(),
            new FakeInputSource(), GameSettings.CreateFactoryDefaults(), new Random(1));
    }
}
