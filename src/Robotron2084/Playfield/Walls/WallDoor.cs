using Robotron2084.Playfield.Walls.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield.Walls;

/// <summary>
///     One door in a wall: two panels that slide apart from the middle of the opening to open it, and slide back to shut it,
///     like a sliding door on a starship.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade's playfield has no doors (notes §151, §157).</item>
///         <item>
///             It starts shut. It opens when told (<see cref="Open" />) and announces when it is wide open
///             (<see cref="IWallDoorEvents" />), and it shuts when told (<see cref="Close" />). It can be opened and shut as
///             often as it is told; when, and what comes through, is the playfield's business.
///         </item>
///         <item>
///             It slides open in <see cref="WallDoorTuning.OpenTicks" /> and shut in <see cref="WallDoorTuning.CloseTicks" />
///             <see cref="Robotron2084.Core.ArcadeClock.PortTicksPerSecond">ticks</see>, from wherever it is when told. All the
///             sums are whole numbers.
///         </item>
///     </list>
/// </remarks>
public sealed class WallDoor
{
    /// <summary>
    ///     How far open the door is at its widest, in the units <see cref="_openness" /> counts in. It is a whole multiple of
    ///     both <see cref="WallDoorTuning.OpenTicks" /> and <see cref="WallDoorTuning.CloseTicks" />, so that both rates are
    ///     whole numbers.
    /// </summary>
    private const int WideOpen = WallDoorTuning.OpenTicks * WallDoorTuning.CloseTicks;

    /// <summary>How much further open the door is after each tick of opening, in the units <see cref="_openness" /> counts in.</summary>
    private const int OpenRatePerTick = WideOpen / WallDoorTuning.OpenTicks;

    /// <summary>How much less open the door is after each tick of shutting, in the units <see cref="_openness" /> counts in.</summary>
    private const int CloseRatePerTick = WideOpen / WallDoorTuning.CloseTicks;

    private readonly IWallDoorEvents _doorEvents;
    private bool _isOpening;

    /// <summary>How far open the door is: 0 when shut, <see cref="WideOpen" /> when wide open.</summary>
    private int _openness;

    /// <summary>Makes a door that is shut.</summary>
    /// <param name="side">Which wall the door is in.</param>
    /// <param name="centre">
    ///     Where the middle of the opening is along the wall, in port pixels: across from the left edge of the screen for
    ///     the top and bottom walls, down from the top for the walls at the sides.
    /// </param>
    /// <param name="gapLength">How long the opening is along the wall, in port pixels.</param>
    /// <param name="doorEvents">Where the door announces that it has opened.</param>
    public WallDoor(WallDoorSide side, int centre, int gapLength, IWallDoorEvents doorEvents)
    {
        Side = side;
        Centre = centre;
        GapLength = gapLength;
        _doorEvents = doorEvents;
    }

    /// <summary>Where the middle of the opening is along the wall, in port pixels.</summary>
    public int Centre { get; }

    /// <summary>How long the opening is along the wall, in port pixels, when the door is shut.</summary>
    public int GapLength { get; }

    /// <summary>Which wall the door is in.</summary>
    public WallDoorSide Side { get; }

    /// <summary>Moves the door on by one tick. On the tick it comes wide open, it announces that it has opened.</summary>
    public void Tick()
    {
        if (!_isOpening)
        {
            _openness = Math.Max(0, _openness - CloseRatePerTick);
            return;
        }

        if (_openness == WideOpen)
            return;

        _openness = Math.Min(WideOpen, _openness + OpenRatePerTick);
        if (_openness == WideOpen)
            _doorEvents.RaiseDoorOpened(this);
    }

    /// <summary>Starts the door sliding open, from wherever it is.</summary>
    public void Open()
    {
        _isOpening = true;
    }

    /// <summary>Starts the door sliding shut, from wherever it is.</summary>
    public void Close()
    {
        _isOpening = false;
    }

    /// <summary>Gets how long the opening is now, in port pixels: 0 when the door is shut, the whole gap when it is wide open.</summary>
    public int GetOpenLength()
    {
        return GapLength * _openness / WideOpen;
    }

    /// <summary>Where the opening starts along the wall, in port pixels.</summary>
    public int GetStart()
    {
        return Centre - (GapLength / 2);
    }

    /// <summary>Where the opening ends along the wall, in port pixels.</summary>
    public int GetEnd()
    {
        return GetStart() + GapLength;
    }

    /// <summary>Says whether the door is shut and staying shut: the panels have met in the middle, and it has not been told to open.</summary>
    public bool IsShut()
    {
        return _openness == 0 && !_isOpening;
    }

    /// <summary>Says whether the door is wide open: the panels are all the way apart.</summary>
    public bool IsWideOpen()
    {
        return _openness == WideOpen;
    }
}
