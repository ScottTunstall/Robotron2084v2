using System.Collections.Immutable;
using Microsoft.Xna.Framework;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield.WaveStart;

/// <summary>
///     One animation frame being beamed in on a brain wave. Its pixels come on in groups, sparkling, and go off
///     again, until the whole animation frame is there.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRT2.ASM</c> <c>TRNSPT</c> (the three ways a step
///             changes the pixels), <c>TMAKE</c> and <c>UPDATE</c>
///         </item>
///         <item>Disassembly: the transporter overlay's update routine (<c>RTORG</c>, <c>$4140</c>)</item>
///     </list>
///     "Transport" is the arcade's own name for beaming the robots in at the start of a brain wave. The
///     arcade keeps one of these in a spare buffer for all the robots that show the same animation frame,
///     and draws it for each of them 50 times a second. That is why it is a class of its own rather than
///     part of a robot. A step takes the next entry of <see cref="TransporterTuning.Steps" />, and turns
///     one group of pixels on, on with a sparkle, or off. The arcade stores two pixels to a byte, a
///     column at a time, so a group names pixels by byte, and this class maps them back to a pixel's
///     place. Where a plain "on" meets a pixel that is still sparkling, the arcade mixes the two colour
///     numbers; here the pixel simply takes its own colour.
/// </remarks>
public sealed class TransportImage
{
    /// <summary>
    ///     The value stored in <see cref="_pixelStates" /> for a pixel that is not showing. <see cref="GetPixel" /> returns it
    ///     for such a pixel.
    /// </summary>
    public const int PixelOff = -1;

    /// <summary>
    ///     The value stored in <see cref="_pixelStates" /> for a pixel that is showing its own colour. <see cref="GetPixel" />
    ///     returns it for such a pixel.
    /// </summary>
    public const int PixelOwnColour = -2;

    /// <summary>How many sparkle picks there are for an image to choose from.</summary>
    public const int SparkleSetPickCount = 8;

    /// <summary>Whether each pixel of the animation frame has a colour, and so can be turned on.</summary>
    private readonly bool[] _drawnInTemplate;

    /// <summary>
    ///     What each pixel is showing, a row at a time: <see cref="PixelOff" />, <see cref="PixelOwnColour" />, or a
    ///     sparkle's palette number.
    /// </summary>
    private readonly int[] _pixelStates;

    /// <summary>Where in the sparkle colours this image's own set of them starts.</summary>
    private readonly int _sparkleSetStart;

    /// <summary>The place in the sequence of the next step.</summary>
    private int _nextStep;

    /// <summary>Starts an empty image of an animation frame.</summary>
    /// <param name="template">The animation frame's pixels, a row at a time. A pixel with no colour is a gap.</param>
    /// <param name="width">The animation frame's width in pixels. It must be even, as the arcade stores two pixels to a byte.</param>
    /// <param name="height">The animation frame's height in rows.</param>
    /// <param name="sparkleSetPick">Which of the eight sparkle picks this image uses, from 0 to 7.</param>
    public TransportImage(Color[] template, int width, int height, int sparkleSetPick)
    {
        Template = [.. template];
        Width = width;
        Height = height;
        _pixelStates = new int[width * height];
        Array.Fill(_pixelStates, PixelOff);
        _drawnInTemplate = [.. template.Select(pixel => pixel.A > 0)];
        _sparkleSetStart = TransporterTuning.SparkleSetByPick[sparkleSetPick] * TransporterTuning.SparkleColoursPerSet;
    }

    /// <summary>The animation frame's height in rows.</summary>
    public int Height { get; }

    /// <summary>The animation frame's own pixels: a copy of those it was made from.</summary>
    public ImmutableArray<Color> Template { get; }

    /// <summary>The animation frame's width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets what a pixel is showing.</summary>
    /// <param name="x">The pixel's column.</param>
    /// <param name="y">The pixel's row.</param>
    /// <returns><see cref="PixelOff" />, <see cref="PixelOwnColour" />, or a palette number from 0 to 15 for a sparkle.</returns>
    public int GetPixel(int x, int y)
    {
        return _pixelStates[(y * Width) + x];
    }

    /// <summary>Says whether the sequence has run out: nothing more will change.</summary>
    public bool IsFinished()
    {
        return _nextStep > TransporterTuning.StepCount;
    }

    /// <summary>Does one step of the sequence, which the arcade does once a frame.</summary>
    /// <param name="random">Where the sparkle's starting point comes from.</param>
    public void Step(Random random)
    {
        if (IsFinished())
            return;

        if (_nextStep == TransporterTuning.StepCount)
        {
            _nextStep++;
            return;
        }

        int step = TransporterTuning.Steps[_nextStep++];
        var group = TransporterTuning.Groups[(step & TransporterTuning.GroupMask) - 1];
        if ((step & TransporterTuning.OffBit) != 0)
            TurnOff(group);
        else if ((step & TransporterTuning.SparkleBit) != 0)
            TurnOnSparkling(group, random);
        else
            TurnOnOwnColour(group);
    }

    /// <summary>Works out where a pixel is, from the byte it is in and which half of the byte it is.</summary>
    /// <param name="byteIndex">The byte, counting a column at a time.</param>
    /// <param name="half">Which half of the byte: <c>0xF0</c> for the left pixel, otherwise the right.</param>
    /// <param name="pixel">The pixel's place, counting a row at a time.</param>
    /// <returns>False when the byte is past the end of the animation frame.</returns>
    private bool TryGetPixelIndex(int byteIndex, int half, out int pixel)
    {
        var bytesInPicture = Width / 2 * Height;
        var column = byteIndex / Height;
        var isLeftPixel = half == 0xF0;
        var x = (column * 2) + 1;
        if (isLeftPixel)
            x = column * 2;

        var y = byteIndex % Height;
        pixel = (y * Width) + x;
        return byteIndex < bytesInPicture;
    }

    /// <summary>Turns a group of pixels off.</summary>
    /// <param name="group">The pixels, each named by its byte and which half of the byte it is.</param>
    private void TurnOff(IReadOnlyList<(int ByteIndex, int Half)> group)
    {
        foreach (var (byteIndex, half) in group)
        {
            if (!TryGetPixelIndex(byteIndex, half, out var pixel))
                return;

            _pixelStates[pixel] = PixelOff;
        }
    }

    /// <summary>Turns a group of pixels on, each in its own colour.</summary>
    /// <param name="group">The pixels, each named by its byte and which half of the byte it is.</param>
    private void TurnOnOwnColour(IReadOnlyList<(int ByteIndex, int Half)> group)
    {
        foreach (var (byteIndex, half) in group)
        {
            if (!TryGetPixelIndex(byteIndex, half, out var pixel))
                return;

            if (_drawnInTemplate[pixel])
                _pixelStates[pixel] = PixelOwnColour;
        }
    }

    /// <summary>Turns a group of pixels on, each sparkling in a colour from this image's set.</summary>
    /// <param name="group">The pixels, each named by its byte and which half of the byte it is.</param>
    /// <param name="random">Where the sparkle's starting point comes from.</param>
    private void TurnOnSparkling(IReadOnlyList<(int ByteIndex, int Half)> group, Random random)
    {
        var sparkle = _sparkleSetStart + random.Next(8);
        foreach (var (byteIndex, half) in group)
        {
            if (!TryGetPixelIndex(byteIndex, half, out var pixel))
                return;

            if (!_drawnInTemplate[pixel])
                continue;

            var colourPair = TransporterTuning.SparkleColours[sparkle++ % TransporterTuning.SparkleColours.Count];
            var isLeftPixel = half == 0xF0;
            _pixelStates[pixel] = colourPair & 0x0F;
            if (isLeftPixel)
                _pixelStates[pixel] = colourPair >> 4;
        }
    }
}
