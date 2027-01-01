using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.Core;
using Robotron2084.Entities;
using Robotron2084.Graphics;

namespace Robotron2084.Playfield.WaveStart;

/// <summary>
///     Beams the robots in at the start of a brain wave. Each robot's animation frame is built up out of sparkling
///     pixels, and robots that show the same animation frame share one build-up.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Original source: <c>RRT2.ASM</c> <c>TRNSTV</c> (which shares an image
///             between robots with the same animation frame, up to sixteen each), <c>TRNLP</c> and <c>ROBUP</c>;
///             <c>RRG23.ASM</c> starts it with <c>MAKP TRANST</c> when <c>BRNCNT</c> is not zero
///         </item>
///         <item>Disassembly: the transporter overlay (<c>RTORG</c>, <c>$4140</c>)</item>
///     </list>
///     <para>
///         Every fiftieth of a second
///         it takes one step of each image, and it draws each image where its robots stand. The sound is the
///         transporter's own (<see cref="Audio.Sound.PlayTransporter" />). Other waves use the strip appear
///         instead (<see cref="WaveMaterialisation" />). "Transporter" is the arcade's own name for beaming
///         the robots in at the start of a brain wave (<c>RRT2.ASM</c> is titled <c>TRANSPORTER</c>).
///     </para>
/// </remarks>
public sealed class RobotTransporter
{
    /// <summary>The most robots that share one image: the first, and then fifteen more.</summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Original source: <c>RRT2.ASM</c> <c>TRNSTV</c>, <c>CMPY #15</c>.</item>
    ///         <item>Disassembly: the transporter overlay (<c>RTORG</c>, <c>$4140</c>).</item>
    ///     </list>
    /// </remarks>
    private const int RobotsPerImage = 16;

    /// <summary>The images being built up. Robots with the same animation frame share one.</summary>
    private readonly List<TransportImage> _images = [];

    /// <summary>The field's random source, which picks each image's sparkle.</summary>
    private readonly Random _random;

    /// <summary>Each robot being beamed in, with the image it shows.</summary>
    private readonly List<(IEntity RobotEntity, TransportImage TransportImage)> _robots = [];

    /// <summary>
    ///     Builds up, a tick at a time, until it is time for the next fiftieth of a second. It starts with a whole
    ///     fiftieth of a second in it, so that the first step is taken on the first tick, as the arcade takes its first step
    ///     on the frame the wave is set up.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: <c>RRT2.ASM</c> <c>TRNLP</c>, which <c>TRNSTV</c> runs on into before its
    ///             first <c>NAP 1</c>.
    ///         </item>
    ///         <item>Disassembly: the transporter overlay (<c>RTORG</c>, <c>$4140</c>).</item>
    ///     </list>
    /// </remarks>
    private int _clockUnits = ArcadeClock.UnitsPerArcadeFrame;

    /// <summary>Makes a transporter.</summary>
    /// <param name="random">The field's random source, which picks each image's sparkle.</param>
    public RobotTransporter(Random random)
    {
        _random = random;
    }

    /// <summary>Works out which image each robot shares, from the animation frame each is showing.</summary>
    /// <param name="animationFrames">
    ///     The animation frame each robot is showing, in order. Two robots are showing the same one
    ///     when these are the same object.
    /// </param>
    /// <returns>
    ///     The number of the image each robot shares. A new image starts when the animation frame changes, and after
    ///     sixteen robots.
    /// </returns>
    public static int[] AssignImages(IReadOnlyList<object> animationFrames)
    {
        var imageNumbers = new int[animationFrames.Count];
        var imageNumber = -1;
        var robotsSharingImage = 0;
        object? previous = null;
        for (var index = 0; index < animationFrames.Count; index++)
        {
            var sharesImage = imageNumber >= 0 && ReferenceEquals(animationFrames[index], previous) &&
                              robotsSharingImage < RobotsPerImage;
            if (!sharesImage)
            {
                imageNumber++;
                robotsSharingImage = 0;
            }

            robotsSharingImage++;
            previous = animationFrames[index];
            imageNumbers[index] = imageNumber;
        }

        return imageNumbers;
    }

    /// <summary>Starts beaming a set of robots in.</summary>
    /// <param name="robots">The robots, in the order they were made.</param>
    public void Begin(IReadOnlyList<IEntity> robots)
    {
        // A field built without sprites (a test) has robots with no animation frame to beam in; they are simply not shown.
        (IEntity RobotEntity, Texture2D AnimationFrameTexture)[] shown =
        [
            .. robots.OfType<IAnimationFrameSource>()
                .Select(source => (RobotEntity: (IEntity)source, AnimationFrameTexture: source.GetCurrentAnimationFrameTexture()))
                .Where(pair => pair.AnimationFrameTexture is not null)
        ];
        Texture2D[] animationFrameTextures = [.. shown.Select(pair => pair.AnimationFrameTexture)];
        var imageNumbers = AssignImages(animationFrameTextures);

        for (var index = 0; index < shown.Length; index++)
        {
            if (imageNumbers[index] == _images.Count)
                _images.Add(CreateImage(animationFrameTextures[index]));

            _robots.Add((shown[index].RobotEntity, _images[imageNumbers[index]]));
        }
    }

    /// <summary>Draws each image where its robots stand.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="textureSet">The texture set, for the palette and the one-pixel square the pixels are drawn with.</param>
    public void Draw(SpriteBatch spriteBatch, TextureSet textureSet)
    {
        textureSet.BlitterDraw.UsePassThrough();
        foreach (var (robot, transportImage) in _robots)
        {
            var bounds = robot.GetBounds();
            var left = bounds.X + ((bounds.Width - ScreenSize.ToPortPixelsFromArcadePixels(transportImage.Width)) / 2);
            var top = bounds.Y + ((bounds.Height - ScreenSize.ToPortPixelsFromArcadePixels(transportImage.Height)) / 2);
            DrawImage(spriteBatch, textureSet, transportImage, new Point(left, top));
        }
    }

    /// <summary>Says whether every image has run out of steps.</summary>
    public bool IsFinished()
    {
        return _images.All(transportImage => transportImage.IsFinished());
    }

    /// <summary>Moves on by one port tick, which does a step of each image every fiftieth of a second.</summary>
    public void Update()
    {
        _clockUnits += ArcadeClock.UnitsPerPortTick;
        while (_clockUnits >= ArcadeClock.UnitsPerArcadeFrame)
        {
            _clockUnits -= ArcadeClock.UnitsPerArcadeFrame;
            foreach (var transportImage in _images)
                transportImage.Step(_random);
        }
    }

    /// <summary>Draws one image, a pixel at a time.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="textureSet">The texture set, for the palette and the one-pixel square.</param>
    /// <param name="transportImage">The image to draw.</param>
    /// <param name="topLeft">Where the image's top-left corner goes, in port pixels.</param>
    private static void DrawImage(SpriteBatch spriteBatch, TextureSet textureSet, TransportImage transportImage, Point topLeft)
    {
        var pixelSize = ScreenSize.ToPortPixelsFromArcadePixels(1);
        for (var place = 0; place < transportImage.Width * transportImage.Height; place++)
        {
            var x = place % transportImage.Width;
            var y = place / transportImage.Width;
            if (transportImage.GetPixel(x, y) == TransportImage.PixelOff)
                continue;

            var pixelBounds = new Rectangle(topLeft.X + (x * pixelSize), topLeft.Y + (y * pixelSize), pixelSize, pixelSize);
            spriteBatch.Draw(textureSet.WallPixelTexture, pixelBounds, GetPixelColour(textureSet, transportImage, x, y));
        }
    }

    /// <summary>Gets the colour one pixel of an image is drawn in: its own, or the colour it is flashing.</summary>
    /// <param name="textureSet">The texture set, for the palette.</param>
    /// <param name="transportImage">The image.</param>
    /// <param name="x">The pixel's column.</param>
    /// <param name="y">The pixel's row.</param>
    private static Color GetPixelColour(TextureSet textureSet, TransportImage transportImage, int x, int y)
    {
        var pixel = transportImage.GetPixel(x, y);
        if (pixel == TransportImage.PixelOwnColour)
            return transportImage.Template[(y * transportImage.Width) + x];

        return textureSet.BlitterDraw.GetPaletteIndexColour(pixel);
    }

    /// <summary>Makes an empty image for an animation frame, with a sparkle picked at random.</summary>
    /// <param name="animationFrameTexture">The animation frame the image builds up.</param>
    private TransportImage CreateImage(Texture2D animationFrameTexture)
    {
        var pixels = new Color[animationFrameTexture.Width * animationFrameTexture.Height];
        animationFrameTexture.GetData(pixels);
        return new TransportImage(pixels, animationFrameTexture.Width, animationFrameTexture.Height, _random.Next(TransportImage.SparkleSetPickCount));
    }
}
