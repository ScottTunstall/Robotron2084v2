using Robotron2084.Input.Models;

namespace Robotron2084.Input;

/// <summary>Reads one player's input.</summary>
public sealed class BoundPlayerInputSource : IPlayerInputSource
{
    /// <summary>The controls to read.</summary>
    private readonly ControlSettings _controlSettings;

    /// <summary>0 for player 1, 1 for player 2.</summary>
    private readonly int _playerIndex;

    /// <summary>Creates a source that reads one player's input.</summary>
    /// <param name="controlSettings">The controls to read.</param>
    /// <param name="playerIndex">0 for player 1, 1 for player 2.</param>
    public BoundPlayerInputSource(ControlSettings controlSettings, int playerIndex)
    {
        _controlSettings = controlSettings;
        _playerIndex = playerIndex;
    }

    /// <summary>Reads the player's input for this tick.</summary>
    public PlayerInputState Poll()
    {
        return Poll(InputSnapshot.Read());
    }

    /// <summary>Reads the player's input from a given snapshot — the seam the tests use.</summary>
    /// <param name="snapshot">The snapshot to read from.</param>
    private PlayerInputState Poll(InputSnapshot snapshot)
    {
        return _controlSettings.ReadPlayer(_playerIndex, snapshot.KeyboardState, snapshot.PlayerOneGamePadState, snapshot.PlayerTwoGamePadState);
    }
}
