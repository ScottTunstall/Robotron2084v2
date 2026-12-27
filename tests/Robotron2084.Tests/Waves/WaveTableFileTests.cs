using System.Text.Json.Nodes;
using Robotron2084.Entities.Enemies.Electrodes.Models;
using Robotron2084.Persistence;
using Robotron2084.Waves;
using Robotron2084.Waves.Models;
using Xunit;

namespace Robotron2084.Tests.Waves;

/// <summary>A wave table is read from its file, and a file with a mistake in it is refused with a message that says where the mistake is.</summary>
public sealed class WaveTableFileTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"robotron-waves-{Guid.NewGuid():N}.json");

    /// <summary>An EXTENDED table as the game comes with it, for a test to change.</summary>
    private readonly JsonNode _table = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Content", "Waves", "ExtendedWaveTable.json")))!;

    public void Dispose()
    {
        File.Delete(_path);
    }

    [Fact]
    public void AChangeToTheFile_IsAChangeToTheWave()
    {
        _table["Waves"]![0]!["GruntCount"] = 99;
        _table["Waves"]![0]!["ElectrodeType"] = "Block";
        _table["RepeatedCount"] = 10;

        var waveTable = LoadTable();

        Assert.Equal(99, waveTable.GetParameters(1).GruntCount);
        Assert.Equal(ExtendedElectrodeType.Block, waveTable.GetParameters(1).ElectrodeType);
        Assert.Equal(10, waveTable.RepeatedCount);
    }

    [Fact]
    public void AWaveCanBeAdded()
    {
        var addedWave = _table["Waves"]![46]!.DeepClone();
        addedWave["WaveNumber"] = 48;
        addedWave["GruntCount"] = 1;
        _table["Waves"]!.AsArray().Add(addedWave);

        var waveTable = LoadTable();

        Assert.Equal(1, waveTable.GetParameters(48).GruntCount);
        Assert.Equal(25, waveTable.ResolveWave(49));
    }

    [Fact]
    public void WhatTheFileLeavesOut_IsOff()
    {
        string[] optionalNames = ["IsSpecialWave", "IsBonusWave", "TimeLimitInSeconds"];
        foreach (var optionalName in optionalNames)
            _table["Waves"]![0]!.AsObject().Remove(optionalName);

        var waveTableRow = LoadTable().GetParameters(1);

        Assert.False(waveTableRow.IsSpecialWave || waveTableRow.IsBonusWave);
        Assert.Equal(0, waveTableRow.TimeLimitInSeconds);
    }

    [Fact]
    public void AClassicFile_IsRefusedWithAnythingThatOnlyExtendedHas()
    {
        var extendedOnlyNames = typeof(ExtendedWaveTableRow).GetProperties().Select(property => property.Name)
            .Except(typeof(ClassicWaveTableRow).GetProperties().Select(property => property.Name)).ToArray();
        var classicPath = Path.Combine(AppContext.BaseDirectory, "Content", "Waves", "ClassicWaveTable.json");

        Assert.NotEmpty(extendedOnlyNames);
        Assert.All(extendedOnlyNames, name =>
        {
            var classicTable = JsonNode.Parse(File.ReadAllText(classicPath))!;
            classicTable["Waves"]![4]![name] = _table["Waves"]![4]![name]!.DeepClone();
            File.WriteAllText(_path, classicTable.ToJsonString());
            Assert.Contains(name, Assert.Throws<PersistenceException>(() => WaveTableFile.Load<ClassicWaves>(_path)).Message);
        });
    }

    [Fact]
    public void AnExtendedFile_IsNotAClassicOne()
    {
        File.WriteAllText(_path, _table.ToJsonString());

        Assert.Throws<PersistenceException>(() => WaveTableFile.Load<ClassicWaves>(_path));
    }

    [Fact]
    public void AMissingNumber_IsRefused()
    {
        _table["Waves"]![4]!.AsObject().Remove("BrainCount");

        AssertRefused("BrainCount");
    }

    [Fact]
    public void AMisspeltName_IsRefused()
    {
        _table["Waves"]![4]!["TimeLimit"] = 30;

        AssertRefused("TimeLimit");
    }

    [Fact]
    public void TheMessage_SaysWhichLineTheMistakeIsOn()
    {
        File.WriteAllText(_path, "{\n  \"RepeatedCount\": 20,\n  \"RepeatCount\": 20\n}");

        Assert.Contains("Line 3:", Assert.Throws<PersistenceException>(() => WaveTableFile.Load<ExtendedWaves>(_path)).Message);
    }

    [Fact]
    public void AWaveWithNothingInIt_IsRefused()
    {
        _table["Waves"]![4] = null;

        AssertRefused("Wave 5: there is nothing in it.");
    }

    [Fact]
    public void AnElectrodeTypeThatIsNotOne_IsRefused()
    {
        _table["Waves"]![4]!["ElectrodeType"] = "Bricks";

        AssertRefused("$.Waves[4].ElectrodeType");
    }

    [Fact]
    public void AClassicFile_IsRefusedWithAnElectrodeThatTheArcadeDoesNotHave()
    {
        var classicTable = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Content", "Waves", "ClassicWaveTable.json")))!;
        classicTable["Waves"]![4]!["ElectrodeType"] = "Block";
        File.WriteAllText(_path, classicTable.ToJsonString());

        Assert.Contains("$.Waves[4].ElectrodeType", Assert.Throws<PersistenceException>(() => WaveTableFile.Load<ClassicWaves>(_path)).Message);
    }

    [Fact]
    public void AWaveThatCannotBePlayed_IsRefused()
    {
        _table["Waves"]![4]!["DaddyCount"] = 40;

        AssertRefused("Wave 5: The family is 56.");
    }

    [Fact]
    public void AFileThatIsNotJson_IsRefused()
    {
        File.WriteAllText(_path, "GruntCount=15");

        Assert.Contains(_path, Assert.Throws<PersistenceException>(() => WaveTableFile.Load<ExtendedWaves>(_path)).Message);
    }

    [Fact]
    public void AMissingFile_IsRefused()
    {
        Assert.Contains(_path, Assert.Throws<PersistenceException>(() => WaveTableFile.Load<ExtendedWaves>(_path)).Message);
    }

    /// <summary>Checks that the changed table is refused, with a message that names the file and the mistake.</summary>
    /// <param name="expectedMistake">What the message must say.</param>
    private void AssertRefused(string expectedMistake)
    {
        var exception = Assert.Throws<PersistenceException>(LoadTable);

        Assert.Contains(_path, exception.Message);
        Assert.Contains(expectedMistake, exception.Message);
    }

    private ExtendedWaves LoadTable()
    {
        File.WriteAllText(_path, _table.ToJsonString());
        return WaveTableFile.Load<ExtendedWaves>(_path);
    }
}
