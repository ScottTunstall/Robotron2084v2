using System.Collections;
using System.Collections.Immutable;
using System.ComponentModel;
using System.IO;
using Robotron2084.Persistence;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>A wave table is changed and saved as the game reads it, and is never saved while something is wrong with it.</summary>
public sealed class WaveTableViewModelTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"robotron-editor-{Guid.NewGuid():N}.json");

    public WaveTableViewModelTests()
    {
        File.Copy(GetShippedPath("ExtendedWaveTable.json"), _path);
    }

    public void Dispose()
    {
        File.Delete(_path);
    }

    [Theory]
    [InlineData(0, "WaveNumber", "ElectrodeType", "GruntCount")]
    [InlineData(1, "WaveNumber", "ElectrodeType", "IsSpecialWave", "IsBonusWave", "TimeLimitInSeconds")]
    [InlineData(2, "WaveNumber", "ElectrodeType", "IsSpecialWave", "IsBonusWave", "TimeLimitInSeconds")]
    public void TheElectrodeType_ComesStraightAfterTheWaveNumber(int tableIndex, params string[] firstParameterNames)
    {
        var waveParameters = EditorTables.LoadFolder(EditorTables.ShippedFolderPath).WaveTables[tableIndex].Parameters;

        Assert.Equal(firstParameterNames, waveParameters.Take(firstParameterNames.Length).Select(waveParameter => waveParameter.Name));
    }

    [Theory]
    [InlineData("ExtendedWaveTable.json")]
    [InlineData("TwoPlayerSimultaneousExtendedWaveTable.json")]
    public void SavingAnExtendedTableWithNoChanges_WritesTheSameFile(string fileName)
    {
        File.Copy(GetShippedPath(fileName), _path, true);

        EditorTables.Save(EditorTables.LoadExtended(_path));

        Assert.Equal(File.ReadAllBytes(GetShippedPath(fileName)), File.ReadAllBytes(_path));
    }

    [Fact]
    public void SavingTheClassicTableWithNoChanges_WritesTheSameFile()
    {
        File.Copy(GetShippedPath("ClassicWaveTable.json"), _path, true);

        EditorTables.Save(EditorTables.LoadClassic(_path));

        Assert.Equal(File.ReadAllBytes(GetShippedPath("ClassicWaveTable.json")), File.ReadAllBytes(_path));
    }

    [Fact]
    public void AChangeToTheClassicTable_IsInTheFileTheGameReads()
    {
        File.Copy(GetShippedPath("ClassicWaveTable.json"), _path, true);
        var waveTableViewModel = EditorTables.LoadClassic(_path);
        GetCell(waveTableViewModel, 3, "GruntCount").Text = "30";
        waveTableViewModel.RepeatedCount.Text = "10";

        EditorTables.Save(waveTableViewModel);

        var classicWaves = WaveTableFile.Load<ClassicWaves>(_path);
        Assert.Equal(30, classicWaves.GetParameters(3).GruntCount);
        Assert.Equal(10, classicWaves.RepeatedCount);
    }

    [Fact]
    public void AnyClassicWave_CanHaveAnyOfTheArcadesElectrodes_AndNoOther()
    {
        File.Copy(GetShippedPath("ClassicWaveTable.json"), _path, true);
        var waveTableViewModel = EditorTables.LoadClassic(_path);
        foreach (var row in waveTableViewModel.Rows)
            row["ElectrodeType"].Text = "Spiral";

        EditorTables.Save(waveTableViewModel);
        Assert.All(WaveTableFile.Load<ClassicWaves>(_path).Waves, wave => Assert.Equal("Spiral", wave.ElectrodeType.ToString()));

        waveTableViewModel.Rows[0]["ElectrodeType"].Text = "Block";
        Assert.Throws<InvalidOperationException>(waveTableViewModel.CreateWavesToSave);
    }

    [Fact]
    public void EveryParameterOfAWave_HasACell()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);

        Assert.Equal(typeof(ExtendedWaveTableRow).GetProperties().Length, waveTableViewModel.Rows[0].Cells.Length);
        Assert.Equal(WaveTableFile.Load<ExtendedWaves>(_path).Waves, waveTableViewModel.Rows.Select(row => row.GetWave()));
    }

    [Fact]
    public void AChange_IsInTheFileTheGameReads()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        GetCell(waveTableViewModel, 3, "GruntCount").Text = "99";
        GetCell(waveTableViewModel, 3, "BerzerkSpeak").Checked = false;
        GetCell(waveTableViewModel, 3, "ElectrodeType").Text = "Block";
        waveTableViewModel.RepeatedCount.Text = "10";
        Assert.True(waveTableViewModel.HasUnsavedChanges);

        EditorTables.Save(waveTableViewModel);

        var waveTable = WaveTableFile.Load<ExtendedWaves>(_path);
        Assert.False(waveTableViewModel.HasUnsavedChanges);
        Assert.Equal(99, waveTable.GetParameters(3).GruntCount);
        Assert.False(waveTable.GetParameters(3).BerzerkSpeak);
        Assert.Equal("Block", waveTable.GetParameters(3).ElectrodeType.ToString());
        Assert.Equal(10, waveTable.RepeatedCount);
    }

    [Theory]
    [InlineData("GruntCount", "")]
    [InlineData("GruntCount", "lots")]
    [InlineData("GruntCount", "1.5")]
    [InlineData("GruntCount", "-1")]
    [InlineData("GruntCount", "151")]
    [InlineData("GruntCount", "99999999999")]
    [InlineData("MommyCount", "41")]
    [InlineData("TankShellSpeed", "256")]
    [InlineData("GruntMoveDelay", "0")]
    [InlineData("GruntReserveCount", "1")]
    [InlineData("ElectrodeType", "Bricks")]
    public void AnythingInvalidOrExcessive_CannotBeSaved_AndLeavesTheFileAlone(string parameterName, string text)
    {
        var before = File.ReadAllBytes(_path);
        var waveTableViewModel = EditorTables.LoadExtended(_path);

        GetCell(waveTableViewModel, 5, parameterName).Text = text;

        Assert.StartsWith("Wave 5: ", Assert.Single(waveTableViewModel.Problems));
        Assert.Throws<InvalidOperationException>(waveTableViewModel.CreateWavesToSave);
        Assert.Equal(before, File.ReadAllBytes(_path));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("48")]
    [InlineData("")]
    [InlineData("x")]
    public void ARepeatedCountThatIsWrong_CannotBeSaved(string text)
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);

        waveTableViewModel.RepeatedCount.Text = text;

        Assert.Single(waveTableViewModel.Problems);
        Assert.True(waveTableViewModel.RepeatedCount.HasErrors);
        Assert.Throws<InvalidOperationException>(waveTableViewModel.CreateWavesToSave);
    }

    [Fact]
    public void PuttingAMistakeRight_LetsTheTableBeSaved()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var cell = GetCell(waveTableViewModel, 5, "GruntCount");

        cell.Text = "9999";
        Assert.True(cell.HasErrors);
        cell.Text = "30";

        Assert.False(cell.HasErrors);
        Assert.Empty(waveTableViewModel.Problems);
        EditorTables.Save(waveTableViewModel);
        Assert.Equal(30, WaveTableFile.Load<ExtendedWaves>(_path).GetParameters(5).GruntCount);
    }

    [Fact]
    public void AFamilyThatIsTooBig_MarksEachOfItsNumbers_AndNoOthers()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);

        GetCell(waveTableViewModel, 5, "DaddyCount").Text = "30";

        var markedNames = waveTableViewModel.Rows[4].Cells.Where(cell => cell.HasErrors).Select(cell => cell.Name);
        Assert.Equal(["MommyCount", "DaddyCount", "MikeyCount"], markedNames);
        Assert.Contains("There is only room for 40", Assert.Single(GetCell(waveTableViewModel, 5, "MommyCount").GetErrors(null).Cast<string>()));
    }

    [Fact]
    public void TheTimeLimit_CanOnlyBeChangedInABonusWave()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);

        Assert.All(waveTableViewModel.Rows, row =>
            Assert.Equal(GetCell(waveTableViewModel, row.WaveNumber, "IsBonusWave").Checked, GetCell(waveTableViewModel, row.WaveNumber, "TimeLimitInSeconds").IsEnabled));
        Assert.Contains(waveTableViewModel.Rows, row => GetCell(waveTableViewModel, row.WaveNumber, "TimeLimitInSeconds").IsEnabled);
        Assert.All(waveTableViewModel.Rows.SelectMany(row => row.Cells).Where(cell => cell.Name != "TimeLimitInSeconds"), cell => Assert.True(cell.IsEnabled));
    }

    [Fact]
    public void SwitchingABonusWaveOnAndOff_LetsTheTimeLimitBeChanged_AndPutsItBackToNone()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var isBonusWave = GetCell(waveTableViewModel, 3, "IsBonusWave");
        var timeLimit = GetCell(waveTableViewModel, 3, "TimeLimitInSeconds");

        isBonusWave.Checked = true;
        Assert.True(timeLimit.IsEnabled);
        timeLimit.Text = "45";
        EditorTables.Save(waveTableViewModel);
        Assert.Equal(45, WaveTableFile.Load<ExtendedWaves>(_path).GetParameters(3).TimeLimitInSeconds);

        timeLimit.Text = "lots";
        isBonusWave.Checked = false;
        Assert.False(timeLimit.IsEnabled);
        Assert.Empty(waveTableViewModel.Problems);
        EditorTables.Save(waveTableViewModel);
        Assert.Equal(0, WaveTableFile.Load<ExtendedWaves>(_path).GetParameters(3).TimeLimitInSeconds);
    }

    [Fact]
    public void PastingAWave_ChangesEverythingButItsNumber_InTheFileTheGameReads()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var copiedWaveRows = waveTableViewModel.CreateCopy([waveTableViewModel.Rows[4]]);

        waveTableViewModel.Paste(copiedWaveRows, [waveTableViewModel.Rows[8]]);
        Assert.True(waveTableViewModel.HasUnsavedChanges);
        EditorTables.Save(waveTableViewModel);

        var extendedWaves = WaveTableFile.Load<ExtendedWaves>(_path);
        Assert.Equal(extendedWaves.Waves[4] with { WaveNumber = 9 }, extendedWaves.Waves[8]);
        Assert.Equal(5, extendedWaves.Waves[4].WaveNumber);
    }

    [Fact]
    public void PastingABonusWaveOverAnother_AndBack_BringsItsTimeLimit()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var ordinaryWave = waveTableViewModel.CreateCopy([waveTableViewModel.Rows[2]]);
        GetCell(waveTableViewModel, 2, "IsBonusWave").Checked = true;
        GetCell(waveTableViewModel, 2, "TimeLimitInSeconds").Text = "45";
        var bonusWave = waveTableViewModel.CreateCopy([waveTableViewModel.Rows[1]]);
        var timeLimit = GetCell(waveTableViewModel, 3, "TimeLimitInSeconds");

        waveTableViewModel.Paste(bonusWave, [waveTableViewModel.Rows[2]]);
        Assert.Equal("45", timeLimit.Text);
        Assert.True(timeLimit.IsEnabled);

        waveTableViewModel.Paste(ordinaryWave, [waveTableViewModel.Rows[2]]);
        Assert.Equal("0", timeLimit.Text);
        Assert.False(timeLimit.IsEnabled);
    }

    [Fact]
    public void ACopiedWave_StaysAsItWasWhenItWasCopied()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        GetCell(waveTableViewModel, 3, "GruntCount").Text = "21";
        var copiedWaveRows = waveTableViewModel.CreateCopy([waveTableViewModel.Rows[2]]);

        GetCell(waveTableViewModel, 3, "GruntCount").Text = "22";
        waveTableViewModel.Paste(copiedWaveRows, [waveTableViewModel.Rows[3]]);

        Assert.Equal("21", GetCell(waveTableViewModel, 4, "GruntCount").Text);
    }

    [Fact]
    public void AWave_CanOnlyBePastedIntoTheTableItWasCopiedFrom()
    {
        var waveTables = EditorTables.LoadFolder(EditorTables.ShippedFolderPath).WaveTables;

        foreach (var source in waveTables)
        {
            var copiedWaveRows = source.CreateCopy([source.Rows[4]]);
            Assert.Null(source.GetPasteProblem(copiedWaveRows, [source.Rows[8]]));
            Assert.All(waveTables.Where(waveTable => waveTable != source), waveTable =>
            {
                Assert.Contains("another table", waveTable.GetPasteProblem(copiedWaveRows, [waveTable.Rows[8]]));
                Assert.Throws<InvalidOperationException>(() => waveTable.Paste(copiedWaveRows, [waveTable.Rows[8]]));
                Assert.False(waveTable.HasUnsavedChanges);
            });
        }
    }

    [Fact]
    public void RowsFromASpreadsheet_ChangeTheWaves_WhateverTheCapitalsAndTheOrderOfTheColumns()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var copiedWaves = waveTableViewModel.Rows[4..6].Select(row => row.CreateCopy()).ToArray();
        copiedWaves[0]["GruntCount"].Text = "33";
        copiedWaves[0]["IsBonusWave"].Checked = true;
        copiedWaves[0]["TimeLimitInSeconds"].Text = "45";
        var text = ReverseColumns(waveTableViewModel.CreateCopy(copiedWaves).Text).Replace("True", "TRUE").Replace("False", "FALSE");

        var changedRows = waveTableViewModel.Paste(FromSpreadsheet(text), [waveTableViewModel.Rows[8]]);
        EditorTables.Save(waveTableViewModel);

        var waves = WaveTableFile.Load<ExtendedWaves>(_path).Waves;
        Assert.Equal([9, 10], changedRows.Select(row => row.WaveNumber));
        Assert.Equal(waves[4] with { WaveNumber = 9, GruntCount = 33, IsBonusWave = true, TimeLimitInSeconds = 45 }, waves[8]);
        Assert.Equal(waves[5] with { WaveNumber = 10 }, waves[9]);
    }

    [Fact]
    public void CopiedRows_HaveTheHeadingsOfTheGrid_ForASpreadsheet()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);

        var lines = waveTableViewModel.CreateCopy(waveTableViewModel.Rows[4..6]).Text.TrimEnd().Split(Environment.NewLine);

        Assert.Equal(3, lines.Length);
        Assert.StartsWith("Wave Number\tElectrode Type\tSpecial Wave\tBonus Wave\tTime Limit In Seconds\tGrunt Count\t", lines[0]);
        Assert.StartsWith("5\t", lines[1]);
        Assert.StartsWith("6\t", lines[2]);
        Assert.All(lines, line => Assert.Equal(waveTableViewModel.Parameters.Length, line.Split('\t').Length));
    }

    [Theory]
    [InlineData(1, "3 4 5", "3 4 5")]
    [InlineData(3, "3", "3 4 5")]
    [InlineData(2, "3 4 5 6", "3 4 5 6")]
    [InlineData(2, "3 7", "3 7")]
    [InlineData(2, "3 4 5", "3 4")]
    [InlineData(2, "46", "46 47")]
    public void PastingSeveralRows_FillsTheSelectedOnes_OrGoesDownFromTheFirst(int copiedCount, string selectedNumbers, string changedNumbers)
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var copiedWaves = waveTableViewModel.Rows[..copiedCount].Select(row => row.CreateCopy()).ToArray();
        for (var i = 0; i < copiedCount; i++)
            copiedWaves[i]["GruntCount"].Text = $"{100 + i}";

        var changedRows = waveTableViewModel.Paste(waveTableViewModel.CreateCopy(copiedWaves), GetRows(waveTableViewModel, selectedNumbers));

        Assert.Equal(GetRows(waveTableViewModel, changedNumbers), changedRows);
        Assert.Equal(changedRows.Select((_, i) => $"{100 + (i % copiedCount)}"), changedRows.Select(row => row["GruntCount"].Text));
        Assert.Equal(changedRows, waveTableViewModel.Rows.Where(row => row["GruntCount"].Text.StartsWith("10") && row["GruntCount"].Text.Length == 3));
    }

    [Fact]
    public void RowsThatWouldGoPastTheEndOfTheTable_CannotBePasted()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);

        AssertCannotBePasted(waveTableViewModel, waveTableViewModel.CreateCopy(waveTableViewModel.Rows[..3]), "no room", GetRows(waveTableViewModel, "46"));
    }

    [Theory]
    [InlineData("", "There are no copied rows")]
    [InlineData("hello", "Only one value was copied")]
    [InlineData("hello\tthere", "must be the headings")]
    [InlineData("5\tFalse\tFalse\t0\r\n", "must be the headings")]
    [InlineData("Wave Number\tGrunt Count\r\n5\t30\r\n", "Missing: Electrode Type, Special Wave, ")]
    public void TextThatIsNotRowsOfTheTable_CannotBePasted(string text, string problem)
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);

        AssertCannotBePasted(waveTableViewModel, FromSpreadsheet(text), problem, [waveTableViewModel.Rows[8]]);
    }

    [Fact]
    public void HeadingsWithNoRows_OrARowWithValuesMissing_CannotBePasted()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var headings = waveTableViewModel.CreateCopy([]).Text;

        AssertCannotBePasted(waveTableViewModel, FromSpreadsheet(headings), "Only the headings", [waveTableViewModel.Rows[8]]);
        AssertCannotBePasted(waveTableViewModel, FromSpreadsheet(headings + "5\tFalse"), "a value for each heading", [waveTableViewModel.Rows[8]]);
    }

    [Fact]
    public void RowsOfOneGame_CannotReachTheOtherGamesTable_ThroughASpreadsheet()
    {
        var waveTables = EditorTables.LoadFolder(EditorTables.ShippedFolderPath).WaveTables;
        var classic = waveTables.Single(waveTable => waveTable is ClassicWaveTableViewModel);

        foreach (var extended in waveTables.Where(waveTable => waveTable != classic))
        {
            AssertCannotBePasted(classic, FromSpreadsheet(extended.CreateCopy([extended.Rows[4]]).Text), "columns that this table does not have", [classic.Rows[8]]);
            AssertCannotBePasted(extended, FromSpreadsheet(classic.CreateCopy([classic.Rows[4]]).Text), "Missing: ", [extended.Rows[8]]);
        }
    }

    [Fact]
    public void NoSelection_OrOneFromElsewhere_CannotBePastedOver()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var anotherTable = EditorTables.LoadExtended(_path);
        var copiedWaveRows = waveTableViewModel.CreateCopy([waveTableViewModel.Rows[4]]);

        AssertCannotBePasted(waveTableViewModel, copiedWaveRows, "No waves are selected", []);
        AssertCannotBePasted(waveTableViewModel, copiedWaveRows, "No waves are selected", default);
        AssertCannotBePasted(waveTableViewModel, copiedWaveRows, "not in this table", [waveTableViewModel.Rows[8], anotherTable.Rows[9]]);
        Assert.False(anotherTable.HasUnsavedChanges);
    }

    [Theory]
    [InlineData("C:/Waves/ExtendedWaveTable.json")]
    [InlineData("ExtendedWaveTable.json")]
    [InlineData("")]
    public void RowsWithTheWrongFilePath_CannotBePasted(string filePath)
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var text = waveTableViewModel.CreateCopy([waveTableViewModel.Rows[4]]).Text;

        AssertCannotBePasted(waveTableViewModel, new CopiedWaveRows(text, filePath), "another table", [waveTableViewModel.Rows[8]]);
    }

    [Fact]
    public void AFailurePartWayThroughAPaste_LeavesTheTableAbleToFindItsProblems()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var cell = GetCell(waveTableViewModel, 9, "GruntCount");
        var copiedWaveRows = waveTableViewModel.CreateCopy([waveTableViewModel.Rows[4]]);
        PropertyChangedEventHandler fail = (_, _) => throw new NotSupportedException();
        cell.PropertyChanged += fail;

        Assert.Throws<NotSupportedException>(() => waveTableViewModel.Paste(copiedWaveRows, [waveTableViewModel.Rows[8]]));
        cell.PropertyChanged -= fail;
        cell.Text = "lots";

        Assert.StartsWith("Wave 9: Grunt Count", Assert.Single(waveTableViewModel.Problems));
    }

    [Theory]
    [InlineData("\r\n")]
    [InlineData("\r")]
    [InlineData("\n")]
    public void AnyLineEnding_CanBeRead(string lineEnding)
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var text = waveTableViewModel.CreateCopy(waveTableViewModel.Rows[4..6]).Text.Replace(Environment.NewLine, lineEnding);

        var changedRows = waveTableViewModel.Paste(FromSpreadsheet(text), [waveTableViewModel.Rows[8]]);

        Assert.Equal([9, 10], changedRows.Select(row => row.WaveNumber));
        Assert.Equal(waveTableViewModel.Rows[5].GetTexts()[1..], waveTableViewModel.Rows[9].GetTexts()[1..]);
    }

    [Fact]
    public void HeadingsThatAreTheNamesInTheFile_CanBeRead()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var waveLine = waveTableViewModel.CreateCopy([waveTableViewModel.Rows[4]]).Text.Split(Environment.NewLine)[1];
        var headingLine = string.Join('\t', waveTableViewModel.Parameters.Select(waveParameter => waveParameter.Name));

        waveTableViewModel.Paste(FromSpreadsheet($"{headingLine}\r\n{waveLine}"), [waveTableViewModel.Rows[8]]);

        Assert.Equal(waveTableViewModel.Rows[4].GetTexts()[1..], waveTableViewModel.Rows[8].GetTexts()[1..]);
    }

    [Theory]
    [InlineData("24", "Wave 48 plays wave 24 again, wave 49 plays wave 25, and so on.")]
    [InlineData("47", "Wave 48 plays wave 1 again, wave 49 plays wave 2, and so on.")]
    [InlineData("1", "Every wave after wave 47 plays wave 47 again.")]
    [InlineData("0", "")]
    [InlineData("lots", "")]
    public void TheRepeatNote_SaysWhatIsPlayedAfterTheLastWave(string repeatedCount, string repeatNote)
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);

        waveTableViewModel.RepeatedCount.Text = repeatedCount;

        Assert.Equal(repeatNote, waveTableViewModel.GetRepeatNote());
    }

    [Fact]
    public void TheRepeatNote_SaysWhatTheGameDoes()
    {
        var extendedWaves = WaveTableFile.Load<ExtendedWaves>(_path);

        Assert.Equal($"Wave 48 plays wave {extendedWaves.ResolveWave(48)} again, wave 49 plays wave {extendedWaves.ResolveWave(49)}, and so on.",
            EditorTables.LoadExtended(_path).GetRepeatNote());
    }

    [Fact]
    public void MixedLineEndings_CanBeRead()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var lines = waveTableViewModel.CreateCopy(waveTableViewModel.Rows[4..7]).Text.TrimEnd().Split(Environment.NewLine);

        var changedRows = waveTableViewModel.Paste(FromSpreadsheet($"{lines[0]}\r{lines[1]}\r\n{lines[2]}\n{lines[3]}"), [waveTableViewModel.Rows[8]]);

        Assert.Equal(3, changedRows.Length);
    }

    public static TheoryData<string, string> MalformedTexts => new()
    {
        { "{headings}\tGrunt Count\r\n{wave}\t30", "more than one column called: Grunt Count" },
        { "{headings}\tGrunt Colour\r\n{wave}\tred", "does not have: Grunt Colour" },
        { "{headings}\t\r\n{wave}\t30", "a column with no heading" },
        { "{headings}\r\n{wave}\r\n\r\n{wave}", "an empty row" },
        { "{headings}\r\n{wave}\t30", "a value for each heading" },
        { "{headings}\r\n{wave}\r\n5\tFalse", "a value for each heading" },
        { "{headings}\r\n{wave}\0", "cannot be read" },
        { "{headings}\r\n{wave}\u0007", "cannot be read" },
        { "\"Wave\nNumber\"\tGrunt Count\r\n5\t30", "must be the headings" }
    };

    [Theory]
    [MemberData(nameof(MalformedTexts))]
    public void AMalformedText_IsRefused_AndSaysWhy(string textFormat, string problem)
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var lines = waveTableViewModel.CreateCopy([waveTableViewModel.Rows[4]]).Text.TrimEnd().Split(Environment.NewLine);
        var text = textFormat.Replace("{headings}", lines[0]).Replace("{wave}", lines[1]);

        AssertCannotBePasted(waveTableViewModel, FromSpreadsheet(text), problem, [waveTableViewModel.Rows[8]]);
    }

    [Fact]
    public void BlankRowsAndColumnsFromASpreadsheet_AreLeftOut()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var lines = waveTableViewModel.CreateCopy([waveTableViewModel.Rows[4]]).Text.TrimEnd().Split(Environment.NewLine);
        var text = $"\t{lines[0]}\t\r\n\t{lines[1]}\t\r\n{new string('\t', waveTableViewModel.Parameters.Length + 1)}\r\n";

        waveTableViewModel.Paste(FromSpreadsheet(text), [waveTableViewModel.Rows[8]]);

        Assert.Equal(waveTableViewModel.Rows[4].GetTexts()[1..], waveTableViewModel.Rows[8].GetTexts()[1..]);
    }

    [Fact]
    public void AWrongValueFromASpreadsheet_IsMarked_AndCannotBeSaved()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var wave = waveTableViewModel.Rows[4].CreateCopy();
        wave["BerzerkSpeak"].Text = "maybe";

        waveTableViewModel.Paste(FromSpreadsheet(waveTableViewModel.CreateCopy([wave]).Text), [waveTableViewModel.Rows[8]]);

        Assert.True(GetCell(waveTableViewModel, 9, "BerzerkSpeak").HasErrors);
        Assert.StartsWith("Wave 9: Berzerk Robots Talk is \"maybe\"", Assert.Single(waveTableViewModel.Problems));
        Assert.Throws<InvalidOperationException>(waveTableViewModel.CreateWavesToSave);
    }

    [Fact]
    public void ATimeLimitFromASpreadsheet_IsLeftOut_WhenTheWaveIsNotABonusWave()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);
        var wave = waveTableViewModel.Rows[2].CreateCopy();
        wave["TimeLimitInSeconds"].Text = "45";

        waveTableViewModel.Paste(FromSpreadsheet(waveTableViewModel.CreateCopy([wave]).Text), [waveTableViewModel.Rows[8]]);

        Assert.Equal("0", GetCell(waveTableViewModel, 9, "TimeLimitInSeconds").Text);
    }

    [Fact]
    public void PastingEveryRowOverItself_ChangesNothing()
    {
        var waveTableViewModel = EditorTables.LoadExtended(_path);

        waveTableViewModel.Paste(waveTableViewModel.CreateCopy(waveTableViewModel.Rows), waveTableViewModel.Rows);

        Assert.False(waveTableViewModel.HasUnsavedChanges);
    }

    [Fact]
    public void AFileTheGameWouldRefuse_CannotBeLoaded()
    {
        File.WriteAllText(_path, "{ }");

        Assert.Throws<PersistenceException>(() => EditorTables.LoadExtended(_path));
    }

    private static void AssertCannotBePasted(WaveTableViewModel waveTableViewModel, CopiedWaveRows copiedWaveRows, string problem, ImmutableArray<WaveRowViewModel> selectedRows)
    {
        Assert.Contains(problem, waveTableViewModel.GetPasteProblem(copiedWaveRows, selectedRows));
        Assert.Throws<InvalidOperationException>(() => waveTableViewModel.Paste(copiedWaveRows, selectedRows));
        Assert.False(waveTableViewModel.HasUnsavedChanges);
    }

    /// <summary>Makes the copy that is on the clipboard after a spreadsheet has copied some text.</summary>
    private static CopiedWaveRows FromSpreadsheet(string text)
    {
        return new CopiedWaveRows(text, null);
    }

    private static string ReverseColumns(string text)
    {
        return string.Join("\r\n", text.Split(Environment.NewLine).Select(line => string.Join('\t', line.Split('\t').Reverse())));
    }

    private static ImmutableArray<WaveRowViewModel> GetRows(WaveTableViewModel waveTableViewModel, string waveNumbers)
    {
        return [.. waveNumbers.Split(' ').Select(waveNumber => waveTableViewModel.Rows[int.Parse(waveNumber) - 1])];
    }

    private static WaveCellViewModel GetCell(WaveTableViewModel waveTableViewModel, int waveNumber, string parameterName)
    {
        return waveTableViewModel.Rows[waveNumber - 1].Cells.Single(cell => cell.Name == parameterName);
    }

    private static string GetShippedPath(string fileName)
    {
        return Path.Combine(AppContext.BaseDirectory, "Waves", fileName);
    }
}
