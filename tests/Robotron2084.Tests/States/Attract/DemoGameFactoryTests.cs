using Robotron2084.Session.Models;
using Robotron2084.States.Attract;
using Robotron2084.Waves;
using Xunit;

namespace Robotron2084.Tests.States.Attract;

/// <summary>The kinds of game the machine plays by itself, and the turns they take (the EXTENDED one is port only, notes §187).</summary>
public sealed class DemoGameFactoryTests
{
    private readonly DemoGameFactory _demoGameFactory = new(new Random(1));

    [Fact]
    public void Constructor_WithoutRandomNumbers_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new DemoGameFactory(null!));
    }

    [Fact]
    public void Create_TheFirstTime_IsAClassicOnePlayerGameFromWaveOne()
    {
        var demoGameSession = _demoGameFactory.Create();

        Assert.Equal(GameStyle.Classic, demoGameSession.GameSettings.GameStyle);
        Assert.Equal(GameMode.OnePlayer, demoGameSession.GameMode);
        Assert.Equal(1, demoGameSession.GetCurrent().Wave);
    }

    [Fact]
    public void Create_TheSecondTime_IsAnExtendedGameWithTwoPlayersTogether_OnAWaveWithDoors()
    {
        _demoGameFactory.Create();

        var demoGameSession = _demoGameFactory.Create();

        Assert.Equal(GameStyle.Extended, demoGameSession.GameSettings.GameStyle);
        Assert.Equal(GameMode.TwoPlayerSimultaneous, demoGameSession.GameMode);
        var extendedWaves = WaveTables.GetExtended(GameMode.TwoPlayerSimultaneous);
        Assert.All(demoGameSession.PlayerSlots, playerSlot => Assert.True(extendedWaves.GetParameters(playerSlot.Wave).HasRobotsHeldBack()));
    }

    [Fact]
    public void Create_GoesOnTakingTurns()
    {
        var gameStyles = Enumerable.Range(0, 4).Select(_ => _demoGameFactory.Create().GameSettings.GameStyle);

        Assert.Equal([GameStyle.Classic, GameStyle.Extended, GameStyle.Classic, GameStyle.Extended], gameStyles);
    }
}
