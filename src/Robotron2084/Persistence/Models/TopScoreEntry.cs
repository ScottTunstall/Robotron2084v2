namespace Robotron2084.Persistence.Models;

/// <summary>
///     The arcade's "GOD" entry (notes §98.2): the operator's own top score and the
///     name that goes with it (<c>GODSCR</c>/<c>GODINT</c> — up to <see cref="HighScoreTable.TopNameLength" />
///     characters, entered from the service
///     mode's "ENTER GODS NAME"). The port seeds it with a factory value, because the operator side is deliberately out
///     of scope (D-019): the ROM's own ("WILLY ELKTRIX", 151782 — RRTESTC's <c>DEFHSR</c>/<c>DEFGOD</c>) for the CLASSIC
///     table, and the port's own for the EXTENDED one (see <see cref="States.Attract.HighScorePages" />).
/// </summary>
/// <param name="Name">The name that goes with the score.</param>
/// <param name="Score">The score.</param>
public sealed record TopScoreEntry(string Name, int Score);
