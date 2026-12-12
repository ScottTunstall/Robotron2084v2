namespace Robotron2084.Graphics;

/// <summary>
///     Where the next Williams "W" of the attract page's border goes and which palette index it is drawn in:
///     the walk round the screen edge the ROM keeps in <c>$E6</c>/<c>$E8</c>/<c>$EA</c>/<c>$E9</c> and advances at
///     <c>$896C</c> (R5).
/// </summary>
/// <remarks>
///     A lap takes the four sides in turn (right, down, left, up) in 32-pixel steps, and every time it comes back to
///     the top it starts the next lap a little further in (<c>$EA</c>), for eight laps, then starts over.
///     Positions are the ROM's: <see cref="Column" /> is a screen BYTE, which is two arcade pixels, and
///     <see cref="Row" /> is an arcade pixel row.
/// </remarks>
public sealed class WilliamsLogoPath
{
    /// <summary>ROM <c>$89B7</c>: the bottom edge's row. It is the value <see cref="Row" /> is set to along the bottom side.</summary>
    private const int BottomRow = 0xCF;

    /// <summary>ROM <c>$89DA</c>: each W's colour operand steps down by one in both nibbles.</summary>
    private const int ColourOperandStep = 0x11;

    /// <summary>ROM <c>$89C5</c>: a step along the top or bottom edge is 16 bytes, 32 arcade pixels.</summary>
    private const int HorizontalStepColumns = 0x10;

    /// <summary>
    ///     ROM <c>$8987</c>: each lap starts this many bytes further in... It is added to <see cref="_inset" /> each time
    ///     the path goes round once.
    /// </summary>
    private const int LapInsetColumns = 0x02;

    /// <summary>ROM <c>$8989</c>: ...for laps until the inset would reach this, when the walk starts over.</summary>
    private const int LapInsetLimit = 0x10;

    /// <summary>ROM <c>$89A5</c>: the left edge's column. It is the value <see cref="Column" /> is set to along the left side.</summary>
    private const int LeftColumn = 0x05;

    /// <summary>
    ///     ROM <c>$898F</c>: the column the walk starts over from (the ROM's own value, which is not the left edge). It
    ///     is the value <see cref="Column" /> is set to when the path starts a new lap.
    /// </summary>
    private const int RestartColumn = 0x15;

    /// <summary>
    ///     ROM <c>$89C7</c>: the right edge's column; a step that reaches it turns the corner. It is the value
    ///     <see cref="Column" /> is set to along the right side, less <see cref="_inset" />.
    /// </summary>
    private const int RightColumn = 0x85;

    /// <summary>
    ///     ROM <c>$8970</c>: the side counter is taken modulo this. <see cref="_side" /> counts up and goes back to the
    ///     first side after this many.
    /// </summary>
    private const int SideCount = 4;

    /// <summary>
    ///     ROM <c>$8957</c>: the first W's colour operand, both nibbles the palette index. It is the starting value of
    ///     <see cref="ColourOperand" />.
    /// </summary>
    private const int StartColourOperand = 0x77;

    /// <summary>
    ///     ROM <c>$894B</c>: the first W's column, in bytes (10 arcade pixels). It is the starting value of
    ///     <see cref="Column" />.
    /// </summary>
    private const int StartColumn = 0x05;

    /// <summary>
    ///     ROM <c>$894B</c>: the first W's row, and the row of the top edge. It is the starting value of
    ///     <see cref="Row" />.
    /// </summary>
    private const int StartRow = 0x0F;

    /// <summary>ROM <c>$897D</c>: a step along the left or right edge is 32 rows.</summary>
    private const int VerticalStepRows = 0x20;

    private int _inset;
    private int _side;

    /// <summary>Starts at the first W's place in the first colour.</summary>
    public WilliamsLogoPath()
    {
        Reset();
    }

    /// <summary>The W's column in screen bytes (two arcade pixels each).</summary>
    public int Column { get; private set; }

    /// <summary>The W's top row in arcade pixels.</summary>
    public int Row { get; private set; }

    private int ColourOperand { get; set; }

    /// <summary>The palette index the W is drawn in: the colour operand's nibble, 7 down to 1 and round.</summary>
    public int GetPaletteIndex()
    {
        return ColourOperand & 0x0F;
    }

    /// <summary>Puts the walk back at the first W (ROM <c>$894B</c>).</summary>
    public void Reset()
    {
        Column = StartColumn;
        Row = StartRow;
        _side = 0;
        _inset = 0;
        ColourOperand = StartColourOperand;
    }

    /// <summary>Moves on to the next W's place and colour (ROM <c>$896C</c>).</summary>
    public void Step()
    {
        switch (_side % SideCount)
        {
            case 0:
                StepRight();
                break;

            case 1:
                StepDown();
                break;

            case 2:
                StepLeft();
                break;

            default:
                StepUp();
                break;
        }

        StepColour();
    }

    private void StepColour()
    {
        var next = ColourOperand - ColourOperandStep;
        ColourOperand = next;
        if (next <= 0)
            ColourOperand = StartColourOperand;
    }

    private void StepDown()
    {
        var row = Row + VerticalStepRows;
        if (row < BottomRow)
        {
            Row = row;
            return;
        }

        Row = BottomRow;
        Column = (RightColumn - _inset) & 0xFF;
        _side++;
    }

    private void StepLeft()
    {
        var column = Column - HorizontalStepColumns;
        if (column >= 0 && column > LeftColumn)
        {
            Column = column;
            return;
        }

        Column = LeftColumn;
        Row = (BottomRow - (_inset * 2)) & 0xFF;
        _side++;
    }

    private void StepRight()
    {
        var column = Column + HorizontalStepColumns;
        if (column < RightColumn)
        {
            Column = column;
            return;
        }

        Column = RightColumn;
        Row = ((_inset * 2) + StartRow) & 0xFF;
        _side++;
    }

    private void StepUp()
    {
        var row = Row - VerticalStepRows;
        if (row >= 0 && row > StartRow)
        {
            Row = row;
            return;
        }

        var inset = _inset + LapInsetColumns;
        if (inset < LapInsetLimit)
        {
            _inset = inset;
            Column = LeftColumn + _inset;
        }
        else
        {
            _inset = 0;
            Column = RestartColumn;
        }

        Row = StartRow;
        _side++;
    }
}
