using Robotron2084.Audio.Models;
using static Robotron2084.Audio.Models.BerzerkWord;

namespace Robotron2084.Session.RobotSpeech;

/// <summary>
///     Every sentence the Berzerk robots say during a game. Their taunts are in one list for each kind of game and player.
///     <see cref="RobotTaunts" /> and <see cref="WaveStartSpeech" /> pick what to say, and when. Port only.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             There are two kinds of sentence in the lists of taunts. An order sentence is an order word followed by a target, such as GET THE
///             INTRUDER. A must-not-escape sentence says who must not get away, such as THE HUMANOID MUST NOT ESCAPE.
///         </item>
///         <item>
///             The order words are GET, CHARGE, ATTACK, DESTROY, SHOOT and KILL: Berzerk's own first words
///             (<c>berzerk.asm</c> <c>ROBOT_FIRST_WORD_SPEECH_TABLE</c>, <c>$2C2C</c>).
///         </item>
///         <item>
///             Each list of taunts is made by putting every order word in front of every target that list allows, then adding one
///             must-not-escape sentence for each of the people who list says must not get away. With 6 order words and
///             3 targets, that is 18 order sentences, plus the must-not-escape sentences.
///         </item>
///         <item>
///             The targets, and who must not get away, depend on who is on the playfield: one player or two, whether
///             a player is a chicken, or family members with a hulk or a brain around (these are the only robots that can harm the family)
///         </item>
///         <item>
///             Each list of taunts holds every whole sentence once, so a sentence picked from a list at random is as likely as any
///             other in it.
///         </item>
///     </list>
/// </remarks>
public static class BerzerkSpeech
{
    /// <summary>The words that start an order: GET, CHARGE, ATTACK, DESTROY, SHOOT and KILL.</summary>
    private static readonly BerzerkWord[] OrderWords = [Get, Charge, Attack, Destroy, Shoot, Kill];

    /// <summary>"BONUS WAVE": said as a bonus wave starts.</summary>
    public static IReadOnlyList<BerzerkWord> BonusWave { get; } = [Bonus, Wave];

    /// <summary>
    ///     "CHICKEN, FIGHT LIKE A ROBOT": one player on the field, who has done nothing useful for a while
    ///     late in a wave (<see cref="PlayerIdleTimer" />).
    /// </summary>
    /// <remarks>
    ///     Original source: the author's Berzerk disassembly, <c>berzerk.asm</c>
    ///     <c>CHICKEN_FIGHT_LIKE_A_ROBOT_SPEECH_BYTES</c>. Disassembly: <c>$2C35</c>. Its silence after CHICKEN is the word "A"
    ///     at no volume.
    /// </remarks>
    public static IReadOnlyList<BerzerkWord> ChickenFightLikeARobot { get; } = [Chicken, Pause, Fight, Like, A, Robot];

    /// <summary>"CHICKENS, FIGHT LIKE A ROBOT": the same as <see cref="ChickenFightLikeARobot" />, for two players on the field at once.</summary>
    public static IReadOnlyList<BerzerkWord> ChickensFightLikeARobot { get; } = [Chickens, Pause, Fight, Like, A, Robot];

    /// <summary>
    ///     Family members on the field with a hulk or a brain, in any game: an order then IT, THE INTRUDERS or
    ///     THE HUMANS; or THE HUMANS MUST NOT ESCAPE.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<BerzerkWord>> FamilyWithHulksOrBrainsSentences { get; } =
        CreateSentences([[It], [The, Intruders], [The, Humans]], [Humans]);

    /// <summary>"GOT THE HUMANOID": the first of the two sentences the robots say when a player is killed.</summary>
    public static IReadOnlyList<BerzerkWord> GotTheHumanoid { get; } = [Got, The, Humanoid];

    /// <summary>"GOT THE HUMANOIDS": the first of the two they say when every player is killed.</summary>
    public static IReadOnlyList<BerzerkWord> GotTheHumanoids { get; } = [Got, The, Humanoids];

    /// <summary>"GOT THE INTRUDER": the second of the two sentences the robots say when a player is killed.</summary>
    public static IReadOnlyList<BerzerkWord> GotTheIntruder { get; } = [Got, The, Intruder];

    /// <summary>"GOT THE INTRUDERS": the second of the two they say when every player is killed.</summary>
    public static IReadOnlyList<BerzerkWord> GotTheIntruders { get; } = [Got, The, Intruders];

    /// <summary>"GOT IT": what the robots seldom say when a hulk kills a family member.</summary>
    public static IReadOnlyList<BerzerkWord> GotIt { get; } = [Got, It];

    /// <summary>"GOT THE HUMAN": what the robots seldom say when a hulk kills a family member.</summary>
    public static IReadOnlyList<BerzerkWord> GotTheHuman { get; } = [Got, The, Human];

    /// <summary>"INTRUDER ALERT INTRUDER ALERT": said at the start of a game, and when the EvilOttos arrive.</summary>
    public static IReadOnlyList<BerzerkWord> IntruderAlertIntruderAlert { get; } = [Intruder, Alert, Pause, Intruder, Alert];

    /// <summary>The numbers from "ONE" to "TEN", in order: the countdown at the end of a wave's time limit.</summary>
    public static IReadOnlyList<BerzerkWord> NumbersFromOne { get; } = [One, Two, Three, Four, Five, Six, Seven, Eight, Nine, Ten];

    /// <summary>
    ///     One player on the field, in a one-player game or a two-player game where the players take turns, who is not a
    ///     chicken: an order then IT, THE INTRUDER or THE HUMANOID; or THE INTRUDER or THE HUMANOID MUST NOT ESCAPE.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<BerzerkWord>> OnePlayerSentences { get; } =
        CreateSentences([[It], [The, Intruder], [The, Humanoid]], [Intruder, Humanoid]);

    /// <summary>
    ///     One player on the field, as in <see cref="OnePlayerSentences" />, who is a chicken: an order then IT, THE INTRUDER,
    ///     THE HUMANOID or THE CHICKEN; or THE INTRUDER, THE HUMANOID or THE CHICKEN MUST NOT ESCAPE.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<BerzerkWord>> OnePlayerChickenSentences { get; } =
        CreateSentences([[It], [The, Intruder], [The, Humanoid], [The, Chicken]], [Intruder, Humanoid, Chicken]);

    /// <summary>
    ///     Two players on the field at once, neither of them a chicken: KILL IT; an order then THE INTRUDERS or
    ///     THE HUMANOIDS; or THE HUMANOIDS MUST NOT ESCAPE.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<BerzerkWord>> TwoPlayersSentences { get; } =
        [[Kill, It], .. CreateSentences([[The, Intruders], [The, Humanoids]], [Humanoids])];

    /// <summary>
    ///     Two players on the field at once, either of them a chicken: an order then IT, THE INTRUDERS, THE CHICKENS or
    ///     THE HUMANOIDS; or THE HUMANOIDS or THE CHICKENS MUST NOT ESCAPE.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<BerzerkWord>> TwoPlayersChickenSentences { get; } =
        CreateSentences([[It], [The, Intruders], [The, Chickens], [The, Humanoids]], [Humanoids, Chickens]);

    /// <summary>
    ///     Makes every order sentence for some targets, followed by a must-not-escape sentence for each person who must
    ///     not get away.
    /// </summary>
    /// <param name="targetWords">What can follow an order, such as THE INTRUDER.</param>
    /// <param name="mustNotEscapeWords">Who must not get away, each after THE, such as INTRUDER.</param>
    /// <returns>Each order with each target, then THE, each of them, MUST NOT ESCAPE.</returns>
    private static IReadOnlyList<IReadOnlyList<BerzerkWord>> CreateSentences(BerzerkWord[][] targetWords, BerzerkWord[] mustNotEscapeWords)
    {
        var orderSentences = CreateOrderSentences(targetWords);
        var mustNotEscapeSentences = CreateMustNotEscapeSentences(mustNotEscapeWords);
        return [.. orderSentences, .. mustNotEscapeSentences];
    }

    /// <summary>Puts every order word in front of every target.</summary>
    /// <param name="targetWords">What can follow an order, such as THE INTRUDER.</param>
    /// <returns>One sentence for each order word with each target, order word by order word.</returns>
    private static List<IReadOnlyList<BerzerkWord>> CreateOrderSentences(BerzerkWord[][] targetWords)
    {
        var orderSentences = new List<IReadOnlyList<BerzerkWord>>();
        foreach (var orderWord in OrderWords)
        {
            foreach (var target in targetWords)
            {
                var orderSentence = new List<BerzerkWord> { orderWord };
                orderSentence.AddRange(target);
                orderSentences.Add(orderSentence);
            }
        }

        return orderSentences;
    }

    /// <summary>Says of each person that they must not get away.</summary>
    /// <param name="mustNotEscapeWords">Who must not get away, each after THE, such as INTRUDER.</param>
    /// <returns>One sentence for each person: THE, the person, MUST NOT ESCAPE.</returns>
    private static List<IReadOnlyList<BerzerkWord>> CreateMustNotEscapeSentences(BerzerkWord[] mustNotEscapeWords)
    {
        var mustNotEscapeSentences = new List<IReadOnlyList<BerzerkWord>>();
        foreach (var mustNotEscapeWord in mustNotEscapeWords)
        {
            var mustNotEscapeSentence = new List<BerzerkWord> { The, mustNotEscapeWord, Must, Not, Escape };
            mustNotEscapeSentences.Add(mustNotEscapeSentence);
        }

        return mustNotEscapeSentences;
    }
}
