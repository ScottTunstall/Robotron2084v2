using Microsoft.Xna.Framework;
using Robotron2084.Core;
using Robotron2084.Graphics.Models;

namespace Robotron2084.Graphics;

/// <summary>One flake of a <see cref="Snowstorm" />. It falls from above the screen to below it, again and again. Port only.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>Its place and its speeds are whole numbers of 256ths of an arcade pixel. Its place is the middle of the flake.</item>
///         <item>
///             It swings from side to side as it falls: its sideways speed goes up by <see cref="SwayStep" /> each tick until it
///             reaches its fastest, then down until it is going as fast the other way. Its fastest is
///             <see cref="MaxSwaySpeed" />, or its falling speed if that is less. The wind adds to that.
///         </item>
///         <item>A flake blown off one side of the screen comes back on at the other, at the same height.</item>
///         <item>A flake that has gone below the screen starts again above it, somewhere else, with new speeds.</item>
///     </list>
/// </remarks>
internal sealed class Snowflake
{
    /// <summary>One whole turn, in the units the flake's turn is counted in.</summary>
    public const int FullTurn = 1 << 16;

    /// <summary>The fastest a flake swings sideways, in 256ths of an arcade pixel a tick.</summary>
    private const int MaxSwaySpeed = 64;

    /// <summary>The fastest a flake spins, either way, in parts of a <see cref="FullTurn" /> a tick.</summary>
    private const int MaxTurnSpeed = FullTurn / (QuickestTurnSeconds * ArcadeClock.PortTicksPerSecond);

    /// <summary>How long the flake that spins fastest takes to go right round, in seconds.</summary>
    private const int QuickestTurnSeconds = 4;

    /// <summary>The bottom of the screen, in 256ths of an arcade pixel.</summary>
    private const int ScreenBottom = ScreenSize.HeightInArcadePixels * ScreenSize.SubpixelsPerPixel;

    /// <summary>The right-hand side of the screen, in 256ths of an arcade pixel.</summary>
    private const int ScreenRight = ScreenSize.WidthInArcadePixels * ScreenSize.SubpixelsPerPixel;

    /// <summary>How much a flake's sideways speed changes each tick, in 256ths of an arcade pixel a tick.</summary>
    private const int SwayStep = 1;

    /// <summary>The wind's sideways speed as a share of a flake's falling speed: one part in this many.</summary>
    private const int WindDivisor = 4;

    private readonly Random _random;
    private readonly SnowflakeSizeRow _snowflakeSizeRow;
    private int _fallSpeed;
    private int _maxSwaySpeed;
    private int _swaySpeed;
    private int _swayStep;
    private int _turnSpeed;

    /// <summary>
    ///     Makes a flake. One behind the logos starts anywhere on the screen. One in front starts above it, up to a screen's
    ///     height up, so that a storm of them arrives bit by bit.
    /// </summary>
    /// <param name="snowflakeSizeRow">The flake's size, and how fast flakes of that size fall.</param>
    /// <param name="shade">The flake's shade of white.</param>
    /// <param name="random">Where the flake's random numbers come from.</param>
    public Snowflake(SnowflakeSizeRow snowflakeSizeRow, Color shade, Random random)
    {
        Shade = shade;
        _snowflakeSizeRow = snowflakeSizeRow;
        _random = random;
        StartAboveScreen();
        var startHeight = _random.Next(ScreenBottom);
        if (IsBehindLogos)
            Y = startHeight;
        else
            Y -= startHeight;
    }

    /// <summary>Whether the flake falls behind the page's logos, not in front of them.</summary>
    public bool IsBehindLogos => _snowflakeSizeRow.IsBehindLogos;

    /// <summary>The flake's shade of white: the colour its sprite's own white is multiplied by.</summary>
    public Color Shade { get; }

    /// <summary>How wide and tall the flake's sprite is drawn, in arcade pixels.</summary>
    public int SizeArcadePixels => _snowflakeSizeRow.SizeArcadePixels;

    /// <summary>How far round the flake has turned, from 0 up to a <see cref="FullTurn" />.</summary>
    public int Turn { get; private set; }

    /// <summary>Where the middle of the flake is across, in 256ths of an arcade pixel.</summary>
    public int X { get; private set; }

    /// <summary>Where the middle of the flake is down, in 256ths of an arcade pixel. Above the screen it is below zero.</summary>
    public int Y { get; private set; }

    /// <summary>Moves the flake on by one port tick: down, sideways and round.</summary>
    public void Update()
    {
        Y += _fallSpeed;
        if (Y > ScreenBottom + GetMargin())
        {
            StartAboveScreen();
            return;
        }

        Sway();
        X = WrapAcrossScreen(X + _swaySpeed + (_fallSpeed / WindDivisor));
        Turn = (Turn + _turnSpeed + FullTurn) % FullTurn;
    }

    /// <summary>Puts the flake just out of sight above the screen, at a random place across, with new random speeds.</summary>
    private void StartAboveScreen()
    {
        X = _random.Next(ScreenRight);
        Y = -GetMargin();
        Turn = _random.Next(FullTurn);
        _fallSpeed = _random.Next(_snowflakeSizeRow.MinFallSpeed, _snowflakeSizeRow.MaxFallSpeed + 1);
        _maxSwaySpeed = Math.Min(MaxSwaySpeed, _fallSpeed);
        _swaySpeed = _random.Next(-_maxSwaySpeed, _maxSwaySpeed + 1);
        _swayStep = SwayStep;
        _turnSpeed = _random.Next(-MaxTurnSpeed, MaxTurnSpeed + 1);
    }

    /// <summary>Changes the sideways speed by one step, and turns the change round when the flake is swinging at full speed.</summary>
    private void Sway()
    {
        if (_swaySpeed >= _maxSwaySpeed)
            _swayStep = -SwayStep;
        else if (_swaySpeed <= -_maxSwaySpeed)
            _swayStep = SwayStep;

        _swaySpeed += _swayStep;
    }

    /// <summary>Brings a place that is out of sight past one side of the screen back on at the other side.</summary>
    /// <param name="x">The place across, in 256ths of an arcade pixel.</param>
    private int WrapAcrossScreen(int x)
    {
        var margin = GetMargin();
        var right = ScreenRight + margin;
        if (x > right)
            return -margin;

        if (x < -margin)
            return right;

        return x;
    }

    /// <summary>
    ///     Gets how far past the edge of the screen the middle of the flake must be for none of it to show, in 256ths of an
    ///     arcade pixel. It is the flake's whole size, which is enough however far round it has turned.
    /// </summary>
    private int GetMargin()
    {
        return SizeArcadePixels * ScreenSize.SubpixelsPerPixel;
    }
}
