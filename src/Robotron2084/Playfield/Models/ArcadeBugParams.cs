using Robotron2084.Persistence;

namespace Robotron2084.Playfield.Models;

/// <summary>Which of the arcade's bugs a playfield keeps. Each is a switch in the game's settings.</summary>
/// <param name="TankShellBugEnabled">True when a shell that fizzles out stays on the wave's shell count, as in the arcade.</param>
/// <param name="BrainsChaseMikeyBugEnabled">True when every brain starts the wave chasing the first Mikey, as in the arcade.</param>
public sealed record ArcadeBugParams(
    bool TankShellBugEnabled = GameSettings.FactoryTankShellBugEnabled,
    bool BrainsChaseMikeyBugEnabled = GameSettings.FactoryBrainsChaseMikeyBugEnabled);
