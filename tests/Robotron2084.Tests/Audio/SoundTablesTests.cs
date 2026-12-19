using Robotron2084.Audio;
using Robotron2084.Audio.Models;
using Robotron2084.Entities.Models;
using Robotron2084.Level;
using Robotron2084.Level.Models;
using Xunit;

namespace Robotron2084.Tests.Audio;

public class SoundTablesTests
{
    [Theory]
    [InlineData(EnemyKind.Electrode, "PostKill")]
    [InlineData(EnemyKind.Grunt, "RobotHit")]
    [InlineData(EnemyKind.Hulk, "HulkHit")]
    [InlineData(EnemyKind.Spheroid, "CircleKill")]
    [InlineData(EnemyKind.Enforcer, "EnforcerKill")]
    [InlineData(EnemyKind.Quark, "SquareKill")]
    [InlineData(EnemyKind.Tank, "TankKill")]
    [InlineData(EnemyKind.Brain, "BrainKill")]
    [InlineData(EnemyKind.Prog, "ProgKill")]
    [InlineData(EnemyKind.Spark, "SparkKill")]
    [InlineData(EnemyKind.TankShell, "ShellKill")]
    [InlineData(EnemyKind.CruiseMissile, "CruiseMissileKill")]
    public void EachKind_PlaysItsOwnKillSound(EnemyKind kind, string table)
    {
        var expected = typeof(SoundTables).GetField(table)!.GetValue(null);

        Assert.Same(expected, EnemyKinds.GetInfo(kind).LaserHitSound);
    }

    [Fact]
    public void EveryTable_MatchesTheMainROMsOwnBytes()
    {
        var rom = RomFiles.ReadOrSkip(RomFiles.MainRom);

        foreach (var table in SoundTables.All)
        {
            List<byte> expected = [(byte)table.Priority];
            foreach (var entry in table.Entries)
                expected.AddRange([entry.Repetitions, entry.LengthVblanks, entry.SoundNumber]);

            expected.Add(0); // a repeat count of 0 ends the table
            var actual = rom[table.RomTableAddress..(table.RomTableAddress + expected.Count)];
            Assert.True(expected.SequenceEqual(actual),
                $"The table at ${table.RomTableAddress:X4} does not match the ROM.");
        }
    }

    [Fact]
    public void TheLaserIsLASSND_NotTheTwoPlayerStartSound()
    {
        // RRG23: LASSND FCB $D0,$01,$08,1,0 and ST2SND FCB $F0,$01,$10,$25,0.
        Assert.Equal(0xD0, SoundTables.PlayerLaser.Priority);
        Assert.Equal([new SoundTableRow(1, 8, 0x01)], SoundTables.PlayerLaser.Entries);
        Assert.Equal([new SoundTableRow(1, 16, 0x25)], SoundTables.StartTwoPlayers.Entries);
    }
}
