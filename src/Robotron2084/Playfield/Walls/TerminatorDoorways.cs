using Robotron2084.Core;
using Robotron2084.Entities;
using Robotron2084.Entities.Enemies.HunterKillers;
using Robotron2084.Entities.Extensions;
using Robotron2084.Playfield.Spawning;
using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tuning;
using Robotron2084.Waves.Models;

namespace Robotron2084.Playfield.Walls;

/// <summary>
///     Brings in the robots of a Terminator wave: group after group of Terminators through doors in the walls, each bigger than
///     the last, and a hunter killer through the top wall. In any other wave it does nothing. Port only (notes §175).
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>The first group comes in as the life starts, and each of the others a time after the one before (<see cref="TerminatorTuning.SecondsBetweenGroups" />).</item>
///         <item>A group comes in through walls no player is near, as the robots of other waves with doors do. If there is none, it waits.</item>
///         <item>The hunter killer comes in after <see cref="HunterKillerTuning.SecondsToArrival" /> seconds, or as soon as every Terminator is destroyed. It does not wait for the players to move away.</item>
///         <item>Nothing comes in until every door is shut, so a group and the hunter killer never use a door together.</item>
///         <item>
///             After a death nobody is put back on the playfield, which would be too much for the player. Everyone who is left
///             comes in again through the walls, from the first small group on.
///         </item>
///     </list>
/// </remarks>
internal sealed class TerminatorDoorways
{
    /// <summary>The Terminators coming through the doors that are open.</summary>
    private readonly List<DoorwayBatch> _batches = [];

    private readonly DoorwayReleaseSchedule? _doorwayReleaseSchedule;
    private readonly PlayField _playField;

    /// <summary>How many Terminators each door that is opening is to let in.</summary>
    private readonly Dictionary<WallDoorSide, int> _terminatorsForDoors = [];

    private readonly WallDoors _wallDoors;

    /// <summary>How many groups have come in during this life.</summary>
    private int _groupsReleased;

    /// <summary>The hunter killer while it is on its way through the top wall.</summary>
    private HunterKiller? _hunterKillerComingIn;

    /// <summary>True from when the top wall's door is opened for the hunter killer until it is there.</summary>
    private bool _isDoorOpeningForHunterKiller;

    /// <summary>True until the top wall's door is opened for the hunter killer.</summary>
    private bool _isHunterKillerWaiting;

    /// <summary>How many Terminators are waiting for a door to be opened for them.</summary>
    private int _terminatorsWaiting;

    private int _ticksToHunterKiller = HunterKillerTuning.SecondsToArrival * ArcadeClock.PortTicksPerSecond;
    private int _ticksToNextGroup;

    /// <summary>Makes the doorways for a life.</summary>
    /// <param name="playField">The playfield the robots come on to.</param>
    /// <param name="wallDoors">The doors they come through.</param>
    /// <param name="random">Picks the walls. A wave that is not a Terminator wave takes no random numbers.</param>
    public TerminatorDoorways(PlayField playField, WallDoors wallDoors, Random random)
    {
        _playField = playField;
        _wallDoors = wallDoors;
        if (playField.WaveParams.TerminatorWave is not { } terminatorWave)
            return;

        _terminatorsWaiting = terminatorWave.Terminators;
        _isHunterKillerWaiting = terminatorWave.HasHunterKiller;
        _doorwayReleaseSchedule = new DoorwayReleaseSchedule(playField.GetPlayfieldBounds(), random, TerminatorTuning.DoorsPerGroup);
    }

    /// <summary>Counts the robots that have still to come in: the Terminators, and the hunter killer.</summary>
    public int CountRobotsWaiting()
    {
        var waiting = CountTerminatorsWaiting();
        return _isHunterKillerWaiting || _isDoorOpeningForHunterKiller ? waiting + 1 : waiting;
    }

    /// <summary>
    ///     Gets who is left for the next life: everyone who has not been destroyed, whether or not they had come in. Null when
    ///     this is not a Terminator wave.
    /// </summary>
    public TerminatorWaveParams? GetTerminatorWaveForNextLife()
    {
        if (_playField.WaveParams.TerminatorWave is null)
            return null;

        var playfieldEntities = _playField.PlayfieldEntities;
        return new TerminatorWaveParams(
            CountTerminatorsWaiting() + playfieldEntities.Terminators.CountAlive(),
            _isHunterKillerWaiting || _isDoorOpeningForHunterKiller || playfieldEntities.HunterKillers.AnyAlive());
    }

    /// <summary>Says whether a door that has opened was opened for the robots of a Terminator wave.</summary>
    /// <param name="door">The door.</param>
    public bool IsForTerminatorWave(WallDoor door)
    {
        return IsForHunterKiller(door) || _terminatorsForDoors.ContainsKey(door.Side);
    }

    /// <summary>Lets the robots a door was opened for start to come through it.</summary>
    /// <param name="door">The door, which has just opened.</param>
    public void Admit(WallDoor door)
    {
        if (IsForHunterKiller(door))
        {
            _isDoorOpeningForHunterKiller = false;
            _hunterKillerComingIn = _playField.MidWaveSpawners.HunterKillerSpawner.Spawn(door);
            return;
        }

        if (_terminatorsForDoors.Remove(door.Side, out var terminators))
            _batches.Add(new DoorwayBatch(door, [.. Enumerable.Repeat(EnemyKind.Terminator, terminators)], TerminatorTuning.TicksBetweenRows));
    }

    /// <summary>Moves on by one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>: lets through who is due, shuts the doors that are done with, and opens more when it is time.</summary>
    public void Update()
    {
        if (_doorwayReleaseSchedule is null)
            return;

        _ticksToNextGroup = Math.Max(0, _ticksToNextGroup - 1);
        _ticksToHunterKiller = Math.Max(0, _ticksToHunterKiller - 1);
        LetTerminatorsThrough();
        ShutHunterKillersDoorWhenIn();
        if (_wallDoors.Doors.Count > 0)
            return;

        if (IsHunterKillerDue())
            OpenDoorForHunterKiller();
        else if (_terminatorsWaiting > 0 && _ticksToNextGroup == 0)
            OpenDoorsForNextGroup(_doorwayReleaseSchedule);
    }

    /// <summary>Counts the Terminators who are not on the playfield yet, even those whose door has been opened.</summary>
    private int CountTerminatorsWaiting()
    {
        var terminators = _terminatorsWaiting;
        foreach (var terminatorsForDoor in _terminatorsForDoors.Values)
            terminators += terminatorsForDoor;

        foreach (var batch in _batches)
            terminators += batch.CountRobotsToCome();

        return terminators;
    }

    /// <summary>Says whether a door is the one that has been opened for the hunter killer.</summary>
    /// <param name="door">The door.</param>
    private bool IsForHunterKiller(WallDoor door)
    {
        return _isDoorOpeningForHunterKiller && door.Side == WallDoorSide.North;
    }

    /// <summary>Says whether the hunter killer comes in now: its time is up, or there is nobody else left to fight.</summary>
    private bool IsHunterKillerDue()
    {
        if (!_isHunterKillerWaiting)
            return false;

        return _ticksToHunterKiller == 0 || (CountTerminatorsWaiting() == 0 && !_playField.PlayfieldEntities.Terminators.AnyAlive());
    }

    /// <summary>Lets the next row of Terminators through each open door when it is due, and shuts a door once all of its have come.</summary>
    private void LetTerminatorsThrough()
    {
        for (var i = _batches.Count - 1; i >= 0; i--)
        {
            var batch = _batches[i];
            batch.Tick();
            if (batch.IsRowDue())
            {
                var row = Math.Min(TerminatorTuning.TerminatorsPerRow, batch.CountRobotsToCome());
                _playField.MidWaveSpawners.TerminatorSpawner.Spawn(batch.Door, row);
                batch.RecordRow(row);
            }

            if (!batch.HasLetAllThrough())
                continue;

            _wallDoors.Close(batch.Door.Side);
            _batches.RemoveAt(i);
        }
    }

    /// <summary>Opens the doors for the next group of Terminators, who are shared out between them, and starts the wait for the group after.</summary>
    /// <param name="doorwayReleaseSchedule">Picks the walls.</param>
    private void OpenDoorsForNextGroup(DoorwayReleaseSchedule doorwayReleaseSchedule)
    {
        var sides = doorwayReleaseSchedule.GetSidesToOpen(_playField.Players);
        if (sides.Count == 0)
            return;

        var group = Math.Min(_groupsReleased, TerminatorTuning.GroupSizes.Length - 1);
        var groupSize = Math.Min(_terminatorsWaiting, TerminatorTuning.GroupSizes[group]);
        for (var i = 0; i < sides.Count; i++)
        {
            // The first doors take one more each when the group does not share out evenly.
            var terminators = (groupSize + sides.Count - 1 - i) / sides.Count;
            if (terminators == 0)
                continue;

            _terminatorsForDoors.Add(sides[i], terminators);
            _wallDoors.Open(sides[i]);
        }

        _terminatorsWaiting -= groupSize;
        if (_groupsReleased < TerminatorTuning.SecondsBetweenGroups.Length)
            _ticksToNextGroup = TerminatorTuning.SecondsBetweenGroups[_groupsReleased] * ArcadeClock.PortTicksPerSecond;

        _groupsReleased++;
    }

    /// <summary>Opens the top wall's door for the hunter killer, wide enough for it.</summary>
    private void OpenDoorForHunterKiller()
    {
        _isHunterKillerWaiting = false;
        _isDoorOpeningForHunterKiller = true;
        _wallDoors.Open(WallDoorSide.North, HunterKillerTuning.DoorGapArcadePixels);
    }

    /// <summary>Shuts the top wall's door once the hunter killer is inside the wall, or has been destroyed on the way.</summary>
    private void ShutHunterKillersDoorWhenIn()
    {
        if (_hunterKillerComingIn is not { } hunterKiller || (hunterKiller.IsAlive() && hunterKiller.IsComingIn))
            return;

        _hunterKillerComingIn = null;
        _wallDoors.Close(WallDoorSide.North);
    }
}
