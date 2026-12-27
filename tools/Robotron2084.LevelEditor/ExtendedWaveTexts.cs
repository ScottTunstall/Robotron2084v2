using System.Collections.Frozen;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>What the editor says about each of the things in an EXTENDED wave. The grid, the dialog and the messages all take their words from here.</summary>
public static class ExtendedWaveTexts
{
    private static readonly FrozenDictionary<string, WaveParameterText> TextsByParameterName = new Dictionary<string, WaveParameterText>
    {
        [nameof(ExtendedWaveTableRow.WaveNumber)] = new("Wave Number",
            "Which wave this is. It cannot be changed."),
        [nameof(ExtendedWaveTableRow.GruntCount)] = new("Grunt Count",
            "How many grunts there are when the wave starts."),
        [nameof(ExtendedWaveTableRow.ElectrodeCount)] = new("Electrode Count",
            "How many electrodes there are when the wave starts."),
        [nameof(ExtendedWaveTableRow.MommyCount)] = new("Mommy Count",
            "How many Mommies there are to rescue. A wave has room for 40 family members in all."),
        [nameof(ExtendedWaveTableRow.DaddyCount)] = new("Daddy Count",
            "How many Daddies there are to rescue. A wave has room for 40 family members in all."),
        [nameof(ExtendedWaveTableRow.MikeyCount)] = new("Mikey Count",
            "How many Mikeys there are to rescue. A wave has room for 40 family members in all."),
        [nameof(ExtendedWaveTableRow.HulkCount)] = new("Hulk Count",
            "How many hulks there are when the wave starts. Hulks cannot be killed."),
        [nameof(ExtendedWaveTableRow.BrainCount)] = new("Brain Count",
            "How many brains there are when the wave starts. Brains turn family members into progs."),
        [nameof(ExtendedWaveTableRow.SpheroidCount)] = new("Spheroid Count",
            "How many spheroids there are when the wave starts. Spheroids drop enforcers."),
        [nameof(ExtendedWaveTableRow.QuarkCount)] = new("Quark Count",
            "How many quarks there are when the wave starts. Quarks drop tanks."),
        [nameof(ExtendedWaveTableRow.MaxEnforcersPerSpheroid)] = new("Most Enforcers Per Spheroid",
            "The most enforcers one spheroid can drop. Each spheroid drops a random number of them, from 1 up to this. This number will be multiplied by 2 inside the game, which then halves what it picks, so 5 still means up to 5 enforcers."),
        [nameof(ExtendedWaveTableRow.MaxTanksPerQuark)] = new("Most Tanks Per Quark",
            "The most tanks one quark can drop. Each quark drops a random number of them, from 1 up to this. This number will be multiplied by 2 inside the game, which then halves what it picks, so 5 still means up to 5 tanks."),
        [nameof(ExtendedWaveTableRow.GruntMoveDelay)] = new("Grunt Move Delay",
            "The longest a grunt waits between steps. A lower number makes the grunts faster."),
        [nameof(ExtendedWaveTableRow.ShortestGruntMoveDelay)] = new("Shortest Grunt Move Delay",
            "Grunts speed up as the wave goes on. This is how short their move delay can get. A lower number lets them end up faster."),
        [nameof(ExtendedWaveTableRow.EnforcerFireDelay)] = new("Enforcer Fire Delay",
            "The longest an enforcer waits between shots. A lower number makes enforcers shoot more often."),
        [nameof(ExtendedWaveTableRow.SpheroidDropDelay)] = new("Spheroid Drop Delay",
            "The longest a spheroid waits before it drops an enforcer. A lower number means the enforcers come sooner."),
        [nameof(ExtendedWaveTableRow.HulkMoveDelay)] = new("Hulk Move Delay",
            "How long a hulk waits between steps. A lower number makes the hulks faster."),
        [nameof(ExtendedWaveTableRow.BrainFireDelay)] = new("Brain Fire Delay",
            "The longest a brain waits before it fires a cruise missile. A lower number makes brains fire more often."),
        [nameof(ExtendedWaveTableRow.BrainMoveDelay)] = new("Brain Move Delay",
            "How long a brain waits between steps. A lower number makes the brains faster."),
        [nameof(ExtendedWaveTableRow.TankFireDelay)] = new("Tank Fire Delay",
            "How long a tank waits between shots. A lower number makes tanks shoot more often."),
        [nameof(ExtendedWaveTableRow.TankShellSpeed)] = new("Tank Shell Speed",
            "How fast tank shells fly. A higher number makes them faster."),
        [nameof(ExtendedWaveTableRow.QuarkDropDelay)] = new("Quark Drop Delay",
            "The longest a quark waits before it drops its first tank. The next ones come about twice as quickly. A lower number means the tanks come sooner."),
        [nameof(ExtendedWaveTableRow.QuarkMaxSpeed)] = new("Quark Top Speed",
            "The fastest a quark can move. A higher number makes the quarks faster."),
        [nameof(ExtendedWaveTableRow.ElectrodeType)] = new("Electrode Type",
            "What the electrodes look like. They kill any player who touches them, and you can shoot them. A Block is different: it only gets in the way, and nothing can destroy it. In December, waves 1 to 7 have Christmas electrodes instead, unless you choose Block."),
        [nameof(ExtendedWaveTableRow.IsSpecialWave)] = new("Special Wave",
            "Tick this for a wave that is meant as a treat or a nasty shock. Players are not told off for leaving family members behind, and the wave does not count towards earning a bonus wave."),
        [nameof(ExtendedWaveTableRow.IsBonusWave)] = new("Bonus Wave",
            "Tick this to announce BONUS WAVE, on the screen and out loud, as the wave starts. Only a bonus wave can have a time limit."),
        [nameof(ExtendedWaveTableRow.TimeLimitInSeconds)] = new("Time Limit In Seconds",
            "How long the players have before the wave ends. 0 means there is no time limit. Tick Bonus Wave first, because only a bonus wave can have one."),
        [nameof(ExtendedWaveTableRow.BerzerkRobotCount)] = new("Berzerk Robot Count",
            "How many Berzerk robots there are when the wave starts."),
        [nameof(ExtendedWaveTableRow.GruntReserveCount)] = new("Grunts Held Back",
            "How many extra grunts come in through the doors later in the wave. Doors Opened Each Time must be at least 1 to let them in."),
        [nameof(ExtendedWaveTableRow.SpheroidReserveCount)] = new("Spheroids Held Back",
            "How many extra spheroids come in through the doors later in the wave. Doors Opened Each Time must be at least 1 to let them in."),
        [nameof(ExtendedWaveTableRow.QuarkReserveCount)] = new("Quarks Held Back",
            "How many extra quarks come in through the doors later in the wave. Doors Opened Each Time must be at least 1 to let them in."),
        [nameof(ExtendedWaveTableRow.BerzerkRobotReserveCount)] = new("Berzerk Robots Held Back",
            "How many extra Berzerk robots come in through the doors later in the wave. Doors Opened Each Time must be at least 1 to let them in."),
        [nameof(ExtendedWaveTableRow.Openings)] = new("Doors Opened Each Time",
            "The robots that are held back come in through doors in the walls. This is how many doors open each time."),
        [nameof(ExtendedWaveTableRow.BerzerkSpeak)] = new("Berzerk Robots Talk",
            "Tick this to let the Berzerk robots talk during the wave.")
    }.ToFrozenDictionary();

    /// <summary>Finds what to say about one of the things in a wave.</summary>
    /// <param name="parameterName">Its name in <see cref="ExtendedWaveTableRow" />.</param>
    /// <returns>The words, or null when there are none for it yet.</returns>
    public static WaveParameterText? Find(string parameterName)
    {
        return TextsByParameterName.GetValueOrDefault(parameterName);
    }
}
