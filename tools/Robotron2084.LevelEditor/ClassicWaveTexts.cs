using System.Collections.Frozen;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>What the editor says about each of the things in a CLASSIC wave. The grid, the dialog and the messages all take their words from here.</summary>
public static class ClassicWaveTexts
{
    private static readonly FrozenDictionary<string, WaveParameterText> TextsByParameterName = new Dictionary<string, WaveParameterText>
    {
        [nameof(ClassicWaveTableRow.WaveNumber)] = new("Wave Number",
            "Which wave this is. It cannot be changed."),
        [nameof(ClassicWaveTableRow.GruntCount)] = new("Grunt Count",
            "How many grunts there are when the wave starts."),
        [nameof(ClassicWaveTableRow.ElectrodeCount)] = new("Electrode Count",
            "How many electrodes there are when the wave starts."),
        [nameof(ClassicWaveTableRow.MommyCount)] = new("Mommy Count",
            "How many Mommies there are to rescue. A wave has room for 40 family members in all."),
        [nameof(ClassicWaveTableRow.DaddyCount)] = new("Daddy Count",
            "How many Daddies there are to rescue. A wave has room for 40 family members in all."),
        [nameof(ClassicWaveTableRow.MikeyCount)] = new("Mikey Count",
            "How many Mikeys there are to rescue. A wave has room for 40 family members in all."),
        [nameof(ClassicWaveTableRow.HulkCount)] = new("Hulk Count",
            "How many hulks there are when the wave starts. Hulks cannot be killed."),
        [nameof(ClassicWaveTableRow.BrainCount)] = new("Brain Count",
            "How many brains there are when the wave starts. Brains turn family members into progs."),
        [nameof(ClassicWaveTableRow.SpheroidCount)] = new("Spheroid Count",
            "How many spheroids there are when the wave starts. Spheroids drop enforcers."),
        [nameof(ClassicWaveTableRow.QuarkCount)] = new("Quark Count",
            "How many quarks there are when the wave starts. Quarks drop tanks."),
        [nameof(ClassicWaveTableRow.MaxEnforcersPerSpheroid)] = new("Most Enforcers Per Spheroid",
            "The most enforcers one spheroid can drop. Each spheroid drops a random number of them, from 1 up to this. This number will be multiplied by 2 inside the game, which then halves what it picks, so 5 still means up to 5 enforcers."),
        [nameof(ClassicWaveTableRow.MaxTanksPerQuark)] = new("Most Tanks Per Quark",
            "The most tanks one quark can drop. Each quark drops a random number of them, from 1 up to this. This number will be multiplied by 2 inside the game, which then halves what it picks, so 5 still means up to 5 tanks."),
        [nameof(ClassicWaveTableRow.GruntMoveDelay)] = new("Grunt Move Delay",
            "The longest a grunt waits between steps. A lower number makes the grunts faster."),
        [nameof(ClassicWaveTableRow.ShortestGruntMoveDelay)] = new("Shortest Grunt Move Delay",
            "Grunts speed up as the wave goes on. This is how short their move delay can get. A lower number lets them end up faster."),
        [nameof(ClassicWaveTableRow.EnforcerFireDelay)] = new("Enforcer Fire Delay",
            "The longest an enforcer waits between shots. A lower number makes enforcers shoot more often."),
        [nameof(ClassicWaveTableRow.SpheroidDropDelay)] = new("Spheroid Drop Delay",
            "The longest a spheroid waits before it drops an enforcer. A lower number means the enforcers come sooner."),
        [nameof(ClassicWaveTableRow.HulkMoveDelay)] = new("Hulk Move Delay",
            "How long a hulk waits between steps. A lower number makes the hulks faster."),
        [nameof(ClassicWaveTableRow.BrainFireDelay)] = new("Brain Fire Delay",
            "The longest a brain waits before it fires a cruise missile. A lower number makes brains fire more often."),
        [nameof(ClassicWaveTableRow.BrainMoveDelay)] = new("Brain Move Delay",
            "How long a brain waits between steps. A lower number makes the brains faster."),
        [nameof(ClassicWaveTableRow.TankFireDelay)] = new("Tank Fire Delay",
            "How long a tank waits between shots. A lower number makes tanks shoot more often."),
        [nameof(ClassicWaveTableRow.TankShellSpeed)] = new("Tank Shell Speed",
            "How fast tank shells fly. A higher number makes them faster."),
        [nameof(ClassicWaveTableRow.QuarkDropDelay)] = new("Quark Drop Delay",
            "The longest a quark waits before it drops its first tank. The next ones come about twice as quickly. A lower number means the tanks come sooner."),
        [nameof(ClassicWaveTableRow.QuarkMaxSpeed)] = new("Quark Top Speed",
            "The fastest a quark can move. A higher number makes the quarks faster."),
        [nameof(ClassicWaveTableRow.ElectrodeType)] = new("Electrode Type",
            "What the electrodes look like. In December, wave 1 has Christmas trees instead, whatever you choose here.")
    }.ToFrozenDictionary();

    /// <summary>Finds what to say about one of the things in a wave.</summary>
    /// <param name="parameterName">Its name in <see cref="ClassicWaveTableRow" />.</param>
    /// <returns>The words, or null when there are none for it yet.</returns>
    public static WaveParameterText? Find(string parameterName)
    {
        return TextsByParameterName.GetValueOrDefault(parameterName);
    }
}
