using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Robotron2084.Graphics.Models;

/// <summary>What <see cref="LargeTitleLetterAppear" /> is made from: the two white masks of the word, and where its letters and the whole picture sit.</summary>
public sealed record LargeTitleLetterAppearParams
{
    /// <summary>Makes the description of a word's appear. The masks are not checked, because the headless test sprite set has none to give.</summary>
    /// <param name="rimTexture">The white mask of the letters' outline.</param>
    /// <param name="coreTexture">The white mask of the letters' body, the same size as the outline.</param>
    /// <param name="spriteSize">The size of each mask, in its own pixels.</param>
    /// <param name="letters">Where each letter sits across the masks.</param>
    /// <param name="origin">Where the whole picture is drawn, in port pixels.</param>
    /// <exception cref="ArgumentNullException">The letters are null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     The mask size is not positive, or a letter starts before the first column or covers no columns.
    /// </exception>
    public LargeTitleLetterAppearParams(Texture2D rimTexture, Texture2D coreTexture, Point spriteSize,
        IReadOnlyList<LetterSpan> letters, Point origin)
    {
        ArgumentNullException.ThrowIfNull(letters);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(spriteSize.X);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(spriteSize.Y);
        if (letters.Any(letter => letter.Start < 0))
            throw new ArgumentOutOfRangeException(nameof(letters), "A letter cannot start before the first column.");

        if (letters.Any(letter => letter.Width <= 0))
            throw new ArgumentOutOfRangeException(nameof(letters), "A letter must be at least one column wide.");

        RimTexture = rimTexture;
        CoreTexture = coreTexture;
        SpriteSize = spriteSize;
        Letters = letters;
        Origin = origin;
    }

    /// <summary>The white mask of the letters' body.</summary>
    public Texture2D CoreTexture { get; }

    /// <summary>Where each letter sits across the masks.</summary>
    public IReadOnlyList<LetterSpan> Letters { get; }

    /// <summary>Where the whole picture is drawn, in port pixels.</summary>
    public Point Origin { get; }

    /// <summary>The white mask of the letters' outline.</summary>
    public Texture2D RimTexture { get; }

    /// <summary>The size of each mask, in its own pixels.</summary>
    public Point SpriteSize { get; }
}
