using Robotron2084.Session;
using Robotron2084.Session.Models;
using Xunit;

namespace Robotron2084.Tests.Session;

/// <summary>Two players can only be on the field at once in an EXTENDED game.</summary>
public sealed class PlayableGameModesTests
{
    [Theory]
    [InlineData(GameStyle.Classic, GameMode.OnePlayer, true)]
    [InlineData(GameStyle.Classic, GameMode.TwoPlayerAlternate, true)]
    [InlineData(GameStyle.Classic, GameMode.TwoPlayerSimultaneous, false)]
    [InlineData(GameStyle.Extended, GameMode.OnePlayer, true)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerAlternate, true)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerSimultaneous, true)]
    public void EachStyle_HasItsOwnGameModes(GameStyle gameStyle, GameMode gameMode, bool isPlayable)
    {
        Assert.Equal(isPlayable, PlayableGameModes.IsPlayable(gameStyle, gameMode));
    }

    [Theory]
    [InlineData(GameStyle.Classic, GameMode.OnePlayer, GameMode.OnePlayer)]
    [InlineData(GameStyle.Classic, GameMode.TwoPlayerAlternate, GameMode.TwoPlayerAlternate)]
    [InlineData(GameStyle.Classic, GameMode.TwoPlayerSimultaneous, GameMode.TwoPlayerAlternate)]
    [InlineData(GameStyle.Extended, GameMode.TwoPlayerSimultaneous, GameMode.TwoPlayerSimultaneous)]
    public void ChangingTheStyle_KeepsTheGameMode_UnlessTheNewStyleDoesNotHaveIt(GameStyle gameStyle, GameMode gameMode, GameMode expectedGameMode)
    {
        Assert.Equal(expectedGameMode, PlayableGameModes.GetClosest(gameStyle, gameMode));
    }
}
