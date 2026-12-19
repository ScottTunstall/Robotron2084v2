using Microsoft.Xna.Framework;
using Robotron2084.Input;
using Robotron2084.Level;
using Robotron2084.Session;
using Robotron2084.States;
using Robotron2084.States.Attract;
using Robotron2084.States.Gameplay;
using Xunit;

namespace Robotron2084.Tests.States.Gameplay;

/// <summary>The tunnel between waves, and the screen it hands over to.</summary>
public sealed class WaveClearStateTests
{
    /// <summary>More ticks than the tunnel and its display time take.</summary>
    private const int TicksToFinishTheTunnel = 10_000;

    [Fact]
    public void TheDemosTunnel_HandsOverToTheDemo_AtTheWaveItsPlayerIsOn()
    {
        var gameStateParams = TestGameStateParams.Create();
        var demoGameSession = GameSession.CreateNewGame(new DemoPlayerInputSource(gameStateParams.Random), 1);
        demoGameSession.GetCurrent().Wave = 3;
        var waveClearState = new WaveClearState(gameStateParams, demoGameSession, isAttractMode: true);
        var gameStateManager = new GameStateManager(waveClearState);

        for (var tick = 0; tick < TicksToFinishTheTunnel && gameStateManager.CurrentGameState == waveClearState; tick++)
            waveClearState.Update(new GameTime(), gameStateManager);

        var attractState = Assert.IsType<AttractState>(gameStateManager.CurrentGameState);
        Assert.Equal(3, attractState.GetDemoWave());
    }
}
