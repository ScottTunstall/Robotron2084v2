using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Robotron2084.AttractMode;
using Robotron2084.AttractMode.Models;
using Robotron2084.Core;
using Robotron2084.Core.Models;
using Robotron2084.Entities.Extensions;
using Robotron2084.Entities.StripEffects;
using Robotron2084.Graphics;
using Robotron2084.Hud;
using Robotron2084.Input;
using Robotron2084.Palette;
using Robotron2084.Playfield;
using Robotron2084.Playfield.Walls;
using Robotron2084.Session;
using Robotron2084.States.Menus;
using Robotron2084.States.Models;
using Robotron2084.Tuning;

namespace Robotron2084.States.Attract;

/// <summary>
///     The arcade's attract MOVIE, the history page (<c>SPAGE</c> running <c>HISTO</c> after <c>FAMPAG</c>'s title, notes
///     §123) —
///     the scripted storyline that plays after INTRO2
///     sits idle (notes §95/§96). It is the ROM's own HISTO page script run by
///     <see cref="AttractMovie" />: the intro screen's text crawl ("ROBOTRON 2084 /
///     INSPIRED BY HIS NEVER ENDING QUEST FOR PROGRESS…"), then the hero, the family,
///     the grunts, the hulk, the spheroid/tank/enforcer scene, the brain's
///     reprogramming and the score electrodes, all on the title's solid $CC wall with the
///     player's score and lives in the HUD.
///     It plays the port's copy of HISTO (<see cref="AttractStoryline" />), in which each page waits until the page
///     before it is done; in the arcade's own timing that changes nothing (notes §147).
///     Draw order follows the screen's own layering: wall, HUD, the title string (the
///     ROM prints it in SPGSUB and the page script never clears above row 48), the
///     character objects, then the story text and the score-row name popups on top.
/// </summary>
public sealed class StorylineState : IGameState, IAttractState
{
    /// <summary>ROM string 128, printed by `SPGSUB` and never cleared by the page script.</summary>
    private const string TitleText = "ROBOTRON 2084";

    private readonly AttractMovie _attractMovie;
    private readonly ButtonEdgeDetector _buttonEdgeDetector = new();
    private readonly GameSession _gameSession;
    private readonly GameStateParams _gameStateParams;
    private readonly IPlayerInputSource _humanPlayerInputSource;
    private readonly PlayfieldWall _playfieldWall;
    private readonly List<StripEffect> _stripEffects = [];
    private readonly TextureSet _textureSet;

    /// <summary>Opens the story at its start, or at the start of a page of it.</summary>
    /// <param name="gameStateParams">The attract screens' shared dependencies.</param>
    /// <param name="startPage">The page to open at, counted from 1, or null to open at the very start.</param>
    public StorylineState(GameStateParams gameStateParams, int? startPage = null)
    {
        _gameStateParams = gameStateParams;
        _textureSet = gameStateParams.TextureSet;
        _humanPlayerInputSource = gameStateParams.PlayerInputSource;

        _playfieldWall = new PlayfieldWall(PlayfieldLayout.GetInnerBounds(), new WallColourCycle());
        _gameSession = GameSession.CreateNewGame(_humanPlayerInputSource, 1);
        var storylineScript = AttractStoryline.Create(AttractMovieData.Rom.Histo);
        _attractMovie = CreateAttractMovie(storylineScript, gameStateParams.Random, startPage);
    }

    public void Draw(SpriteBatch spriteBatch, SpriteFont font)
    {
        _playfieldWall.Draw(spriteBatch, _textureSet.WallPixelTexture, _textureSet.BlitterDraw.GetPaletteIndexColour(AttractTuning.TitleWallPaletteIndex));
        ArcadeHud.DrawScoresAndLives(spriteBatch, _textureSet, _gameSession, PlayfieldLayout.GetInnerBounds(), false);

        ArcadeHud.DrawCentredLargeText(
            spriteBatch,
            _textureSet,
            TitleText,
            HudLayout.ToPortY(AttractTuning.StoryTitleRow),
            HudLayout.HudScorePaletteIndexCurrent);

        DrawObjects(spriteBatch);

        foreach (var explosion in _stripEffects)
            explosion.Draw(spriteBatch);

        DrawTextCells(spriteBatch);

        if (_attractMovie.AttractPageMachine.Message is { } message)
            _textureSet.ArcadeText.DrawSmallFontText(
                spriteBatch,
                message.Text,
                HudLayout.ToPortX(message.X),
                HudLayout.ToPortY(message.Y),
                message.PaletteIndex);
    }

    public void Update(GameTime gameTime, GameStateManager gameStateManager)
    {
        // A human at the coin door opens the menu page, as the arcade's coin/start handler
        // takes the machine back while attract is running.
        if (WasAnyButtonPressed())
        {
            gameStateManager.TransitionTo(new MainMenuState(_gameStateParams));
            return;
        }

        UpdateMovie(gameTime);
        ExplodeShotObjects();
        UpdateStripEffects(gameTime);

        // HISTO ends with DONE2, which the ROM answers with RUNIT: the machine
        // starts its phony-player game.
        if (_attractMovie.IsFinished())
            gameStateManager.TransitionTo(new AttractState(_gameStateParams));
    }

    /// <summary>Gets the page of the story the movie is on, counted from 1. The very start counts as the first page.</summary>
    internal int GetPage()
    {
        return Math.Max(1, _attractMovie.AttractPageMachine.PagesStarted);
    }

    /// <summary>Makes the movie of the story, at its start or at the start of one of its pages.</summary>
    /// <param name="storylineScript">The story's page script.</param>
    /// <param name="random">The game's shared source of random numbers.</param>
    /// <param name="startPage">The page to open at, counted from 1, or null to open at the very start.</param>
    private static AttractMovie CreateAttractMovie(byte[] storylineScript, Random random, int? startPage)
    {
        if (startPage is { } page)
            return AttractMovie.CreateAtPage(AttractMovieData.Rom, storylineScript, random, page);

        return new AttractMovie(AttractMovieData.Rom, storylineScript, random);
    }

    /// <summary>Says whether the human has just pressed any button.</summary>
    private bool WasAnyButtonPressed()
    {
        var humanInputState = _humanPlayerInputSource.Poll();
        return _buttonEdgeDetector.Advance(humanInputState).AnyPressed();
    }

    /// <summary>Moves the movie on by a tick, or by several while it is fast forwarded (dev key Page Up, notes §97).</summary>
    /// <param name="gameTime">How much time has passed since the last update.</param>
    /// <remarks>Fast forward runs the movie's own clock extra times, so a later scene comes without waiting for the text crawl.</remarks>
    private void UpdateMovie(GameTime gameTime)
    {
        _attractMovie.Update(gameTime);
        if (!DeveloperKeys.AttractFastForward)
            return;

        for (var extraUpdate = 1; extraUpdate < DeveloperKeys.AttractFastForwardMultiplier; extraUpdate++)
            _attractMovie.Update(gameTime);
    }

    /// <summary>Starts an explosion for each object the movie has just had shot.</summary>
    private void ExplodeShotObjects()
    {
        foreach (var exploded in _attractMovie.AttractObjectMachine.DrainExplosions())
        {
            var animationFrameTexture = MovieAnimationFrames.Resolve(_textureSet, exploded.Animation, exploded.AnimationFrameIndex);
            if (animationFrameTexture is null)
                continue;

            var explosion = CreateExplosion(exploded, animationFrameTexture);
            _stripEffects.Add(explosion);
        }
    }

    /// <summary>
    ///     Makes the explosion of a shot object, from the sprite it was showing and the direction of a horizontal laser,
    ///     which splits the sprite into rows.
    /// </summary>
    /// <param name="exploded">What was shot, and where.</param>
    /// <param name="animationFrameTexture">The sprite it was showing.</param>
    /// <remarks>Original source: <c>EXPP</c>, whose laser direction is always <c>$FF00</c>.</remarks>
    private static StripEffect CreateExplosion(MovieExplosion exploded, Texture2D animationFrameTexture)
    {
        var bounds = new Rectangle(
            HudLayout.ToPortX(exploded.Column * 2),
            HudLayout.ToPortY(exploded.Row),
            ScreenSize.ToPortPixelsFromArcadePixels(animationFrameTexture.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(animationFrameTexture.Height));
        var movieExplosionSource = new MovieExplosionSource(animationFrameTexture, bounds);
        var clip = GetClip();
        return StripEffect.CreateExplosion(movieExplosionSource, Direction8.Left, clip);
    }

    /// <summary>The movie interior: a strip that falls outside it is dropped (the ROM's clip).</summary>
    private static StripClip GetClip()
    {
        return StripClip.CreateFromPortPixels(PlayfieldLayout.GetInnerBounds());
    }

    /// <summary>Moves the explosions on by a tick, and takes away the ones that are over.</summary>
    /// <param name="gameTime">How much time has passed since the last update.</param>
    private void UpdateStripEffects(GameTime gameTime)
    {
        for (var index = _stripEffects.Count - 1; index >= 0; index--)
        {
            _stripEffects[index].Update(gameTime, null);
            if (!_stripEffects[index].IsAlive())
                _stripEffects.RemoveAt(index);
        }
    }

    /// <summary>Draws a laser bolt: <c>LASPIC</c>, the rotating laser table's horizontal bar.</summary>
    private void DrawLaser(SpriteBatch spriteBatch, MovieObject movieObject)
    {
        var x = HudLayout.ToPortX(movieObject.GetArcadeX());
        var y = HudLayout.ToPortY(movieObject.GetArcadeY());
        var bolt = new Rectangle(x, y, ScreenSize.ToPortPixelsFromArcadePixels(_textureSet.LaserBarTexture.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(_textureSet.LaserBarTexture.Height));
        _textureSet.BlitterDraw.DrawSpriteSolid(spriteBatch, _textureSet.LaserBarTexture, bolt,
            _textureSet.BlitterDraw.GetPaletteIndexColour(PlayerTuning.LaserPaletteIndex));
    }

    /// <summary>
    ///     ROM <c>OPON</c>: the box in the first colour, the object's SHAPE in the second, and — for the
    ///     brain's box — the brain's own sprite over the top (the ROM's second blit, <c>JMP $D018</c>, notes §72.1).
    /// </summary>
    private void DrawMonoBox(SpriteBatch spriteBatch, MovieObject movieObject, Texture2D animationFrameTexture, Rectangle bounds)
    {
        if (movieObject.MonoBoxPaletteIndex != 0)
            _textureSet.BlitterDraw.DrawSolidRectangle(spriteBatch, bounds, _textureSet.BlitterDraw.GetPaletteIndexColour(movieObject.MonoBoxPaletteIndex));

        _textureSet.BlitterDraw.DrawSpriteSolid(spriteBatch, animationFrameTexture, bounds,
            _textureSet.BlitterDraw.GetPaletteIndexColour(movieObject.MonoSilhouettePaletteIndex));
        if (movieObject.BrainVisible)
            _textureSet.BlitterDraw.DrawSprite(spriteBatch, animationFrameTexture, bounds, Color.White);
    }

    private void DrawObjects(SpriteBatch spriteBatch)
    {
        foreach (var movieObject in _attractMovie.AttractObjectMachine.Objects)
            DrawObject(spriteBatch, movieObject);
    }

    /// <summary>Draws one of the movie's objects, if it is shown just now.</summary>
    /// <param name="spriteBatch">The batch to draw into.</param>
    /// <param name="movieObject">The object.</param>
    private void DrawObject(SpriteBatch spriteBatch, MovieObject movieObject)
    {
        if (!IsShown(movieObject))
            return;

        if (movieObject.IsLaser)
        {
            DrawLaser(spriteBatch, movieObject);
            return;
        }

        if (GetAnimationFrameTexture(movieObject) is not { } animationFrameTexture)
            return;

        var bounds = new Rectangle(
            HudLayout.ToPortX(movieObject.GetArcadeX()),
            HudLayout.ToPortY(movieObject.GetArcadeY()),
            ScreenSize.ToPortPixelsFromArcadePixels(animationFrameTexture.Width),
            ScreenSize.ToPortPixelsFromArcadePixels(animationFrameTexture.Height));

        if (movieObject.IsMonoActive)
            DrawMonoBox(spriteBatch, movieObject, animationFrameTexture, bounds);
        else
            _textureSet.BlitterDraw.DrawSprite(spriteBatch, animationFrameTexture, bounds, Color.White);
    }

    private static bool IsShown(MovieObject movieObject)
    {
        return !movieObject.IsDead && (movieObject.IsOnList || movieObject.IsMonoActive);
    }

    private Texture2D? GetAnimationFrameTexture(MovieObject movieObject)
    {
        if (movieObject.Descriptor is not { } descriptor)
            return null;

        return MovieAnimationFrames.Resolve(_textureSet, descriptor.Animation, movieObject.AnimationFrameIndex);
    }

    private void DrawTextCells(SpriteBatch spriteBatch)
    {
        foreach (var cell in _attractMovie.AttractPageMachine.TextCells)
        {
            var index = ArcadeText.GetGlyphIndex(cell.Character);
            if (index >= 0 && index < _textureSet.FontLargeTextures.Length)
                _textureSet.BlitterDraw.DrawGlyphPaletteIndex(
                    spriteBatch,
                    _textureSet.FontLargeTextures,
                    index,
                    HudLayout.ToPortX(cell.X),
                    HudLayout.ToPortY(cell.Y),
                    cell.PaletteIndex);
        }
    }
}
