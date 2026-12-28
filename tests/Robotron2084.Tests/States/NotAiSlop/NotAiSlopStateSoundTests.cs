using Microsoft.Xna.Framework.Input;
using Robotron2084.Audio;
using Robotron2084.States;
using Robotron2084.States.NotAiSlop;
using Robotron2084.States.NotAiSlop.Models;
using Robotron2084.Tests.Audio;
using Xunit;

namespace Robotron2084.Tests.States.NotAiSlop;

/// <summary>The crowd roars once, as the letter settles into its place on the NOT AI SLOP screen. Port only.</summary>
[Collection("SoundFacade")]
public sealed class NotAiSlopStateSoundTests : IDisposable
{
    /// <summary>The sound board's number for the crowd roar, CDR.</summary>
    private const int CrowdRoarSoundNumber = 0x3A;

    /// <summary>More ticks than the whole scene takes.</summary>
    private const int MaxTicks = 2000;

    private readonly GameStateManager _gameStateManager;
    private readonly NotAiSlopState _notAiSlopState;
    private readonly RecordingSink _recordingSink = new();
    private readonly NotAiSlopScene _scene = new(new NotAiSlopTextSizes(200, 214, 120, 130));
    private readonly bool _wasAttractMuted = Sound.AttractMuted;
    private readonly bool _wasEnabled = Sound.Enabled;

    /// <summary>Starts each test on the screen, and listens to the shared sound service with a recording sink.</summary>
    public NotAiSlopStateSoundTests()
    {
        Sound.AttractMuted = false;
        Sound.Enabled = true;
        Sound.Initialise(_recordingSink);
        _notAiSlopState = new NotAiSlopState(TestGameStateParams.Create(), () => new FakeClosableGameState(), _scene);
        _gameStateManager = new GameStateManager(_notAiSlopState);
    }

    /// <summary>Leaves the shared sound service as it was before each test.</summary>
    public void Dispose()
    {
        Sound.Shutdown();
        Sound.Enabled = _wasEnabled;
        Sound.AttractMuted = _wasAttractMuted;
    }

    [Fact]
    public void UntilTheLetterSettles_ThereIsNoSound()
    {
        while (_scene.Phase != NotAiSlopPhase.StandingStill)
        {
            Assert.Empty(_recordingSink.Sends);
            Advance();
        }

        Assert.Equal([CrowdRoarSoundNumber], _recordingSink.SoundNumbers());
    }

    [Fact]
    public void TheCrowdRoars_OnlyOnce()
    {
        AdvanceUntilTheSceneIsOver();

        Assert.Equal([CrowdRoarSoundNumber], _recordingSink.SoundNumbers());
    }

    [Fact]
    public void WithAttractModeSoundOff_ThereIsNoSound()
    {
        Sound.AttractMuted = true;

        AdvanceUntilTheSceneIsOver();

        Assert.Empty(_recordingSink.Sends);
    }

    [Fact]
    public void LeavingTheScreenDuringTheRoar_StopsIt()
    {
        while (_scene.Phase != NotAiSlopPhase.StandingStill)
            Advance();

        _recordingSink.IsSoundPlaying = true;
        Assert.Equal(0, _recordingSink.StopCount);

        Advance(new KeyboardState(Keys.Space));

        Assert.NotSame(_notAiSlopState, _gameStateManager.CurrentGameState);
        Assert.Equal(1, _recordingSink.StopCount);
    }

    [Fact]
    public void MovingOnAfterTheRoar_LeavesTheSoundBoardAlone()
    {
        AdvanceUntilTheSceneIsOver();

        Advance();

        Assert.NotSame(_notAiSlopState, _gameStateManager.CurrentGameState);
        Assert.Equal(0, _recordingSink.StopCount);
    }

    /// <summary>Lets a tick pass, with some keys down and no gamepad in use.</summary>
    private void Advance(KeyboardState keyboardState = default)
    {
        _notAiSlopState.Advance(keyboardState, [], _gameStateManager);
        Sound.Tick();
    }

    /// <summary>Lets the whole scene play out, with nothing pressed.</summary>
    private void AdvanceUntilTheSceneIsOver()
    {
        for (var tick = 0; tick < MaxTicks && !_scene.IsOver(); tick++)
            Advance();

        Assert.True(_scene.IsOver());
    }
}
