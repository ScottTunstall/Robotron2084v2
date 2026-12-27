using Robotron2084.Session.Models;
using Robotron2084.Startup;
using Robotron2084.Startup.Models;
using Xunit;

namespace Robotron2084.Tests.Startup;

/// <summary>The options that start the program straight into a game at a wave.</summary>
public sealed class DirectStartCommandLineTests
{
    [Fact]
    public void WithNoOptions_TheProgramStartsAtTheTitlePage()
    {
        Assert.Null(DirectStartCommandLine.Parse([]));
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("8", 8)]
    [InlineData("255", 255)]
    public void AWaveAlone_StartsAOnePlayerGameInTheChosenStyle(string value, int wave)
    {
        Assert.Equal(new DirectStart(wave), DirectStartCommandLine.Parse(["--wave", value]));
    }

    [Theory]
    [InlineData("one", GameMode.OnePlayer)]
    [InlineData("alternate", GameMode.TwoPlayerAlternate)]
    public void Players_ChoosesThePlayerMode(string value, GameMode gameMode)
    {
        Assert.Equal(new DirectStart(8, gameMode), DirectStartCommandLine.Parse(["--players", value, "--wave", "8"]));
    }

    [Fact]
    public void Simultaneous_IsForAnExtendedGame()
    {
        Assert.Equal(new DirectStart(8, GameMode.TwoPlayerSimultaneous, GameStyle.Extended),
            DirectStartCommandLine.Parse(["--players", "SIMULTANEOUS", "--style", "extended", "--wave", "8"]));
    }

    [Theory]
    [InlineData("classic", GameStyle.Classic)]
    [InlineData("Extended", GameStyle.Extended)]
    public void Style_ChoosesTheGameStyle(string value, GameStyle gameStyle)
    {
        Assert.Equal(new DirectStart(8, GameStyle: gameStyle), DirectStartCommandLine.Parse(["--wave", "8", "--style", value]));
    }

    [Fact]
    public void Invincible_NeedsNoValue()
    {
        Assert.Equal(new DirectStart(8, IsInvincible: true), DirectStartCommandLine.Parse(["--invincible", "--wave", "8"]));
    }

    [Theory]
    [InlineData("--style", "extended")]
    [InlineData("--wave")]
    [InlineData("--wave", "0")]
    [InlineData("--wave", "256")]
    [InlineData("--wave", "-8")]
    [InlineData("--wave", "eight")]
    [InlineData("--wave", "8", "--style")]
    [InlineData("--wave", "8", "--style", "arcade")]
    [InlineData("--wave", "8", "--players", "3")]
    [InlineData("--wave", "8", "--players", "simultaneous")]
    [InlineData("--wave", "8", "--players", "simultaneous", "--style", "classic")]
    [InlineData("--wave", "8", "--level")]
    public void AMistake_IsReportedWithHowToUseTheOptions(params string[] arguments)
    {
        var exception = Assert.Throws<FormatException>(() => DirectStartCommandLine.Parse(arguments));

        Assert.EndsWith(DirectStartCommandLine.Usage, exception.Message, StringComparison.Ordinal);
    }
}
