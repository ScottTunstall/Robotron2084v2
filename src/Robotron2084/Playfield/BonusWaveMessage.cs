using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Hud;
using Robotron2084.Tuning;

namespace Robotron2084.Playfield;

/// <summary>
///     "BONUS WAVE" in front of everything on the playfield, just below where the players start, from the moment a bonus wave
///     starts. The Berzerk robot says it as it starts to fade away. Port only.
/// </summary>
/// <param name="playField">The playfield it is on.</param>
internal sealed class BonusWaveMessage(PlayField playField)
{
    private int _ticksLeft = BonusWaveMessageTuning.FadeTicks;

    /// <summary>Gets how solid the message is: from 1 when the wave starts down to 0, when it cannot be seen.</summary>
    public float GetOpacity()
    {
        return (float)_ticksLeft / BonusWaveMessageTuning.FadeTicks;
    }

    /// <summary>Fades the message by one <see cref="ArcadeClock.PortTicksPerSecond">tick</see>.</summary>
    public void Update()
    {
        if (_ticksLeft > 0)
            _ticksLeft--;
    }

    /// <summary>Draws the message, unless it has faded away. It is drawn after everything else on the playfield.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (_ticksLeft == 0)
            return;

        ArcadeHud.DrawLargeTextInMiddle(spriteBatch, playField.TextureSet, BonusWaveMessageTuning.Text, GetArea(),
            BonusWaveMessageTuning.Colour * GetOpacity());
    }

    /// <summary>Gets the area the message is in the exact middle of, in port pixels: the playfield, moved down.</summary>
    internal Rectangle GetArea()
    {
        var area = playField.GetPlayfieldBounds();
        area.Offset(0, ScreenSize.ToPortPixelsFromArcadePixels(BonusWaveMessageTuning.RowsBelowMiddle));
        return area;
    }
}
