using Robotron2084.Graphics;
using Robotron2084.Session.Models;
using Robotron2084.States.Menus;
using Robotron2084.States.Menus.Models;
using Xunit;

namespace Robotron2084.Tests.States.Menus;

/// <summary>The menu page's rows: what each says, and that the small font can print them.</summary>
public sealed class MainMenuStateTests
{
    [Theory]
    [InlineData(MainMenuLine.Settings)]
    [InlineData(MainMenuLine.DefineInputs)]
    [InlineData(MainMenuLine.DeveloperTools)]
    public void ARowThatOpensAPageHasNoValue(MainMenuLine line)
    {
        Assert.Equal(string.Empty, MainMenuState.GetValue(line, GameMode.OnePlayer, GameStyle.Classic));
    }

    [Theory]
    [InlineData(MainMenuLine.StartGame, "PLAYER MODE")]
    [InlineData(MainMenuLine.GameStyle, "GAME STYLE")]
    [InlineData(MainMenuLine.Settings, "SETTINGS")]
    [InlineData(MainMenuLine.DefineInputs, "DEFINE INPUTS")]
    [InlineData(MainMenuLine.DeveloperTools, "F10 - DEVELOPER TOOLS")]
    public void EachRowSaysItsShortcutKeysAndWhatItDoes(MainMenuLine line, string text)
    {
        Assert.Equal(text, MainMenuState.GetLabel(line));
    }

    [Fact]
    public void EveryRowAndValueIsInTheSmallFontsCharacters()
    {
        foreach (var character in Enum.GetValues<MainMenuLine>().SelectMany(GetTexts).SelectMany(text => text))
            Assert.True(IsInTheSmallFont(character), $"'{character}'");
    }

    [Theory]
    [InlineData(GameMode.OnePlayer, "START ONE PLAYER GAME (F1)")]
    [InlineData(GameMode.TwoPlayerAlternate, "START TWO PLAYER ALTERNATE (F2)")]
    [InlineData(GameMode.TwoPlayerSimultaneous, "START TWO PLAYER SIMULTANEOUS (F3)")]
    public void TheGameRowShowsTheGameChosen(GameMode gameMode, string text)
    {
        Assert.Equal(text, MainMenuState.GetValue(MainMenuLine.StartGame, gameMode, GameStyle.Classic));
    }

    [Fact]
    public void TheGameStyleRowShowsTheGameStyleChosen()
    {
        Assert.Equal("CLASSIC", MainMenuState.GetValue(MainMenuLine.GameStyle, GameMode.OnePlayer, GameStyle.Classic));
        Assert.Equal("EXTENDED", MainMenuState.GetValue(MainMenuLine.GameStyle, GameMode.OnePlayer, GameStyle.Extended));
    }

    /// <summary>Gets a row's label, and every value it can show.</summary>
    private static IEnumerable<string> GetTexts(MainMenuLine line)
    {
        yield return MainMenuState.GetLabel(line);
        foreach (var gameMode in Enum.GetValues<GameMode>())
            foreach (var gameStyle in Enum.GetValues<GameStyle>())
                yield return MainMenuState.GetValue(line, gameMode, gameStyle);
    }

    private static bool IsInTheSmallFont(char character)
    {
        return character == ' ' || ArcadeText.GetGlyphIndex(character) is >= 0 and < 38 or 43 or 36 or 37;
    }
}
