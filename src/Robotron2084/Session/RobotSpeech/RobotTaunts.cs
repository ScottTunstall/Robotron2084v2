using Robotron2084.Audio;
using Robotron2084.Audio.Models;
using Robotron2084.Core;
using Robotron2084.Playfield;
using Robotron2084.Session.Models;
using Robotron2084.Waves.Models;

namespace Robotron2084.Session.RobotSpeech;

/// <summary>
///     The Berzerk robot's taunts during a game: when the robots speak next, and what they say, including what they say
///     when a player is killed (<see cref="SayPlayerKilled" />) or a hulk kills a family member
///     (<see cref="SayHulkKilledFamilyMember" />). Port only. The taunts during a wave are only for a wave with
///     <see cref="WaveParams.EnableBerzerkSpeak" /> on, and what they say about a death is for a
///     <see cref="GameStyle.Extended" /> game: a <see cref="GameStyle.Classic" /> game never has either.
/// </summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             The robots only taunt while they may move (<see cref="PlayField.RobotsFrozen" />), once the wave-end music has
///             finished, and once nothing else is being said or waiting to be said. So a sentence never starts before the
///             last one has finished.
///         </item>
///         <item>
///             When they speak is Berzerk's talk timer: a count of seconds that starts at
///             <see cref="TalkTimerStartSeconds" /> when the game starts and goes down by one each second while the robots
///             are allowed to taunt. When it reaches 0 they say a sentence, and it starts again from 4, 8, 12 or 16 seconds
///             (<see cref="GetRandomTalkTimerSeconds" />). It carries from one wave to the next.
///         </item>
///         <item>
///             What they say depends on whether a player is a chicken (<see cref="PlayerSlot.IsChicken" />), on the
///             <see cref="Models.GameMode" />, and on whether there is a family member on the field with a hulk or a brain
///             (<see cref="BerzerkSpeech" />). A chicken is called one in about every other taunt
///             (<see cref="ChickenCallRandomRange" />).
///         </item>
///         <item>
///             Once the whole family is dead and none of it was rescued, the players are called chickens in the same way, without
///             waiting for the wave to end.
///         </item>
///         <item>
///             Once at least half of the wave's robots that can be killed are gone, players who do nothing useful for
///             <see cref="PlayerIdleTimer.IdleSeconds" /> seconds hear CHICKEN, FIGHT LIKE A ROBOT, without waiting for the talk timer,
///             whether or not there is anyone left to rescue.
///             Only the other taunts are said for a while after it: a time picked at random from
///             <see cref="PlayerIdleTimer.ShortestSecondsBetweenTaunts" /> to
///             <see cref="PlayerIdleTimer.LongestSecondsBetweenTaunts" /> seconds.
///         </item>
///         <item>
///             Each sentence is said at a random pitch and volume, the same for all its words, as the Berzerk robots'
///             taunts are: from deep and slow to high and quick, and from a little quieter to full
///             (<see cref="GetRandomVoiceSetting" />, <see cref="BerzerkVoice" />).
///         </item>
///         <item>
///             Saying a sentence only puts its words in the speech queue, which plays them on the sound system's own
///             thread. Each tick costs a few checks, so the taunts never slow the game.
///         </item>
///     </list>
/// </remarks>
public sealed class RobotTaunts
{
    /// <summary>The longest the talk timer starts again from after a taunt, in seconds.</summary>
    public const int LongestTalkTimerSeconds =
        ShortestTalkTimerSeconds + ((TalkTimerRandomRange - 1) * TalkTimerStepSeconds);

    /// <summary>The shortest the talk timer starts again from after a taunt, in seconds.</summary>
    /// <remarks>
    ///     Original source: <c>berzerk.asm</c> <c>GENERATE_ROBOT_SPEECH</c>, <c>ADD A,$04</c> ("ensure timer is 4 minimum").
    ///     Disassembly: <c>$2BA9</c>.
    /// </remarks>
    public const int ShortestTalkTimerSeconds = 4;

    /// <summary>
    ///     How rarely a chicken is called a chicken: one taunt in this many, on average. Port only: a chicken is called one
    ///     regularly.
    /// </summary>
    private const int ChickenCallRandomRange = 2;

    /// <summary>
    ///     For how many family members in every <see cref="HulkKilledFamilyMemberRandomRange" /> that hulks kill the robots say
    ///     "GOT IT", on average. Port only.
    /// </summary>
    private const int GotItShare = 1;

    /// <summary>
    ///     For how many family members in every <see cref="HulkKilledFamilyMemberRandomRange" /> that hulks kill the robots say
    ///     "GOT THE HUMAN", on average. Port only.
    /// </summary>
    private const int GotTheHumanShare = 1;

    /// <summary>
    ///     How many family members killed by hulks <see cref="GotItShare" /> and <see cref="GotTheHumanShare" /> are out of. The
    ///     robots say nothing for the rest. Port only.
    /// </summary>
    private const int HulkKilledFamilyMemberRandomRange = 16;

    /// <summary>The talk timer when a game starts, in seconds: the robots may taunt on the game's first second.</summary>
    /// <remarks>
    ///     Original source: the author's Berzerk disassembly, <c>berzerk.asm</c>, the game start code that sets
    ///     <c>TALK_TIMER</c> to 1 (<c>INC A / LD ($089B),A</c>). Disassembly: <c>$17E6</c>.
    /// </remarks>
    private const int TalkTimerStartSeconds = 1;

    /// <summary>How many lengths of talk timer there are to pick from: the four values of two random bits.</summary>
    private const int TalkTimerRandomRange = 4;

    /// <summary>The gap between one length of talk timer and the next, in seconds: 4, 8, 12 or 16.</summary>
    /// <remarks>
    ///     Original source: <c>berzerk.asm</c> <c>GENERATE_ROBOT_SPEECH</c>, a random number turned left twice and
    ///     <c>AND $0C</c>, which leaves its lowest two bits worth 4 each. Disassembly: <c>$2BA2</c> to <c>$2BA7</c>.
    /// </remarks>
    private const int TalkTimerStepSeconds = 4;

    /// <summary>
    ///     The bits always set in a taunt's control byte: the top bit of the volume, so it is never below 4, and the bit
    ///     that marks a control byte (<c>berzerk.asm</c> <c>GENERATE_ROBOT_SPEECH</c>, <c>OR $60</c> at <c>$2BB4</c>).
    /// </summary>
    private const int TauntControlByteFixedBits = 0x60;

    /// <summary>
    ///     How many values the random part of a taunt's control byte can take: 0 to <c>$1F</c>, the pitch and the low two
    ///     bits of the volume (<c>berzerk.asm</c> <c>GENERATE_ROBOT_SPEECH</c>, <c>AND $1F</c> at <c>$2BB2</c>).
    /// </summary>
    private const int TauntControlByteRandomRange = 0x20;

    /// <summary>The voice of "BONUS WAVE": deeper than the samples, at full volume. Port only.</summary>
    private static readonly BerzerkVoiceSetting BonusWaveVoiceSetting = new(BerzerkVoice.BonusWavePitch, BerzerkVoice.MaximumVolume);

    /// <summary>The voice of "GOT THE HUMANOID": Berzerk's own control byte for it, <c>$7B</c> (pitch 3, volume 7).</summary>
    /// <remarks>
    ///     Original source: the author's Berzerk disassembly, <c>berzerk.asm</c>
    ///     <c>GOT_THE_HUMANOID_GOT_THE_INTRUDER_SPEECH_BYTES</c>. Disassembly: <c>$2C40</c>.
    /// </remarks>
    private static readonly BerzerkVoiceSetting HumanoidVoiceSetting = BerzerkVoiceSetting.CreateFromControlByte(0x7B);

    /// <summary>The voice of "GOT THE INTRUDER": Berzerk's own control byte for it, <c>$7D</c> (pitch 5, volume 7).</summary>
    /// <remarks>The same routine as <see cref="HumanoidVoiceSetting" />, at <c>$2C45</c>.</remarks>
    private static readonly BerzerkVoiceSetting IntruderVoiceSetting = BerzerkVoiceSetting.CreateFromControlByte(0x7D);

    private readonly Func<bool> _isSpeechBusy;
    private readonly Func<bool> _isWaveEndMusicPlaying;
    private readonly PlayerIdleTimer _playerIdleTimer;
    private readonly Random _random;
    private readonly Action<BerzerkVoiceSetting, SpeechPriority, IReadOnlyList<BerzerkWord>> _sayBerzerkWords;

    /// <summary>
    ///     The talk timer: seconds the robots must be allowed to taunt for before they say the next sentence.
    /// </summary>
    /// <remarks>
    ///     Original source: <c>berzerk.asm</c> <c>TALK_TIMER</c>, counted down in <c>GENERATE_ROBOT_SPEECH</c>.
    ///     Disassembly: <c>$089B</c>, counted down at <c>$2BA0</c>.
    /// </remarks>
    private int _talkTimerSeconds = TalkTimerStartSeconds;

    /// <summary>
    ///     Ticks since the last whole second, which is when the talk timer is counted down. The seconds run on whether or
    ///     not the robots may taunt, as Berzerk's clock of seconds played does.
    /// </summary>
    /// <remarks>
    ///     Original source: <c>berzerk.asm</c>, the job that adds a second to <c>CMOS_TOTAL_SECS_OF_PLAY</c> every 60 frames
    ///     and then calls <c>GENERATE_ROBOT_SPEECH</c>. Disassembly: <c>$21A3</c> to <c>$21C3</c>.
    /// </remarks>
    private int _ticksSinceSecond;

    /// <summary>Makes the taunts for a new game, with the talk timer at <see cref="TalkTimerStartSeconds" />.</summary>
    /// <param name="random">Where the talk timers, the voices and the sentences are picked from.</param>
    /// <param name="isSpeechBusy">Says whether anything is being said or waiting to be said.</param>
    /// <param name="isWaveEndMusicPlaying">Says whether the wave-end music is still playing.</param>
    /// <param name="sayBerzerkWords">
    ///     Has the Berzerk robot say a sentence's words, one after another, at a pitch and volume, and how much the sentence
    ///     matters (<see cref="SpeechPriority" />).
    /// </param>
    public RobotTaunts(Random random, Func<bool> isSpeechBusy, Func<bool> isWaveEndMusicPlaying,
        Action<BerzerkVoiceSetting, SpeechPriority, IReadOnlyList<BerzerkWord>> sayBerzerkWords)
    {
        _random = random;
        _playerIdleTimer = new PlayerIdleTimer(random);
        _isSpeechBusy = isSpeechBusy;
        _isWaveEndMusicPlaying = isWaveEndMusicPlaying;
        _sayBerzerkWords = sayBerzerkWords;
    }

    /// <summary>
    ///     Makes the taunts for a new game, spoken by the game's speech service (<see cref="Speech" />) and held back by
    ///     its wave-end music (<see cref="Sound.IsWaveEndMusicPlaying" />). They draw on a random source of their own, so
    ///     the robots behave the same whether or not they talk.
    /// </summary>
    public static RobotTaunts CreateWithGameSpeech()
    {
        return new RobotTaunts(Random.Shared, Speech.IsBusy, Sound.IsWaveEndMusicPlaying,
            (berzerkVoiceSetting, speechPriority, berzerkWords) => Speech.SayBerzerk(berzerkVoiceSetting, speechPriority, [.. berzerkWords]));
    }

    /// <summary>Says whether a sentence calls a player a chicken: it has CHICKEN or CHICKENS in it.</summary>
    /// <param name="berzerkWords">The sentence's words.</param>
    public static bool IsChickenCall(IReadOnlyList<BerzerkWord> berzerkWords)
    {
        return berzerkWords.Contains(BerzerkWord.Chicken) || berzerkWords.Contains(BerzerkWord.Chickens);
    }

    /// <summary>Gets a sentence for the robots to say, picked at random from those that fit the game just now.</summary>
    /// <param name="gameSession">The game, which says the game mode and who is a chicken.</param>
    /// <param name="playField">The field being played, which says how the family and the robots are doing.</param>
    /// <returns>The sentence's words, in order.</returns>
    /// <remarks>
    ///     When a player is a chicken, one taunt in <see cref="ChickenCallRandomRange" /> on average calls them a chicken,
    ///     picked from the sentences that do; the rest are picked from the sentences that do not. If no sentence fits that
    ///     pick, the sentence is picked from all of them.
    /// </remarks>
    public IReadOnlyList<BerzerkWord> GetRandomSentence(GameSession gameSession, PlayField playField)
    {
        IReadOnlyList<IReadOnlyList<BerzerkWord>> familySentences = IsFamilyWithHulksOrBrains(playField) ? BerzerkSpeech.FamilyWithHulksOrBrainsSentences : [];
        IReadOnlyList<IReadOnlyList<BerzerkWord>> sentences = [.. GetPlayerSentences(gameSession, playField), .. familySentences];
        if (IsChickenTaunted(gameSession, playField))
        {
            var isChickenCallPicked = _random.Next(ChickenCallRandomRange) == 0;
            IReadOnlyList<IReadOnlyList<BerzerkWord>> fittingSentences = [.. sentences.Where(sentence => IsChickenCall(sentence) == isChickenCallPicked)];
            if (fittingSentences.Count > 0)
                sentences = fittingSentences;
        }

        return sentences[_random.Next(sentences.Count)];
    }

    /// <summary>
    ///     Gets how long the talk timer starts again from after a taunt, picked at random as Berzerk picks it: 4, 8, 12 or 16
    ///     seconds, each as likely as the others.
    /// </summary>
    /// <returns>The talk timer, in seconds.</returns>
    public int GetRandomTalkTimerSeconds()
    {
        return ShortestTalkTimerSeconds + (_random.Next(TalkTimerRandomRange) * TalkTimerStepSeconds);
    }

    /// <summary>
    ///     Says whether the robots may taunt just now: the wave has Berzerk speech on, the robots may move, the wave-end
    ///     music has finished, and nothing is being said or waiting to be said.
    /// </summary>
    /// <param name="playField">The field being played.</param>
    public bool IsAllowedToTaunt(PlayField playField)
    {
        return playField.WaveParams.EnableBerzerkSpeak && !playField.RobotsFrozen() && !_isWaveEndMusicPlaying() &&
               !_isSpeechBusy();
    }

    /// <summary>
    ///     Records that a player has killed a robot, destroyed an electrode or rescued a family member, so the robots wait another
    ///     <see cref="PlayerIdleTimer.IdleSeconds" /> seconds before they say CHICKEN, FIGHT LIKE A ROBOT. Port only.
    /// </summary>
    public void RecordPlayerAction()
    {
        _playerIdleTimer.Restart();
    }

    /// <summary>Has the robots say "BONUS WAVE" as a bonus wave starts. Port only.</summary>
    /// <remarks>
    ///     It is <see cref="SpeechPriority.Important" />, so a taunt left over from the wave before does not hold it up. It does not
    ///     wait for the wave-end music, which is turned down while the robots speak.
    /// </remarks>
    public void SayBonusWaveStarted()
    {
        _sayBerzerkWords(BonusWaveVoiceSetting, SpeechPriority.Important, BerzerkSpeech.BonusWave);
    }

    /// <summary>Has the robots say "INTRUDER ALERT INTRUDER ALERT" as the EvilOttos arrive. Port only.</summary>
    /// <remarks>
    ///     It is <see cref="SpeechPriority.Important" />: it stops a taunt being said, and anything waiting to be said, so it is
    ///     heard as they appear.
    /// </remarks>
    public void SayEvilOttosArrived()
    {
        _sayBerzerkWords(BerzerkVoiceSetting.Sample, SpeechPriority.Important, BerzerkSpeech.IntruderAlertIntruderAlert);
    }

    /// <summary>
    ///     Says how many seconds of a wave's time limit are left, from "TEN" down to "ONE". Nothing is said while there are more than
    ///     that, or when the time is up.
    /// </summary>
    /// <param name="secondsLeft">How many seconds are left.</param>
    /// <remarks>It is <see cref="SpeechPriority.Important" />, so the number is said on its second and not after a taunt.</remarks>
    public void SaySecondsLeft(int secondsLeft)
    {
        if (secondsLeft < 1 || secondsLeft > BerzerkSpeech.NumbersFromOne.Count)
            return;

        _sayBerzerkWords(BerzerkVoiceSetting.Sample, SpeechPriority.Important, [BerzerkSpeech.NumbersFromOne[secondsLeft - 1]]);
    }

    /// <summary>
    ///     In EXTENDED, now and then has the robots speak about a family member a hulk has just killed: "GOT THE HUMAN"
    ///     (<see cref="GotTheHumanShare" />) or "GOT IT" (<see cref="GotItShare" />). Port only.
    /// </summary>
    /// <param name="gameSession">The game, which says which game style it is.</param>
    /// <remarks>
    ///     It is <see cref="SpeechPriority.Normal" />: it waits behind anything being said, and a player being killed cuts it
    ///     off. The voice is the one of "GOT THE HUMANOID".
    /// </remarks>
    public void SayHulkKilledFamilyMember(GameSession gameSession)
    {
        ArgumentNullException.ThrowIfNull(gameSession);
        if (gameSession.GameSettings.GameStyle != GameStyle.Extended)
            return;

        var pick = _random.Next(HulkKilledFamilyMemberRandomRange);
        if (pick < GotTheHumanShare)
            _sayBerzerkWords(HumanoidVoiceSetting, SpeechPriority.Normal, BerzerkSpeech.GotTheHuman);
        else if (pick < GotTheHumanShare + GotItShare)
            _sayBerzerkWords(HumanoidVoiceSetting, SpeechPriority.Normal, BerzerkSpeech.GotIt);
    }

    /// <summary>
    ///     In EXTENDED, has the robots say they have got the player they have just killed: "GOT THE HUMANOID", then "GOT THE
    ///     INTRUDER", as Berzerk does. When every player of a two player game has been killed, they say the same in the plural:
    ///     "GOT THE HUMANOIDS", then "GOT THE INTRUDERS".
    /// </summary>
    /// <param name="gameSession">The game, which says which game style it is and whether any player has lives left.</param>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: the author's Berzerk disassembly, <c>berzerk.asm</c> <c>SAY_GOT_THE_HUMANOID_GOT_THE_INTRUDER</c>
    ///             (<c>$2C1F</c>), which the game calls when the player is killed by a robot (<c>$1FB3</c>).
    ///         </item>
    ///         <item>
    ///             They are <see cref="SpeechPriority.Important" />: they stop a taunt being said, and anything waiting to be
    ///             said, so they are heard at once. A CLASSIC game never says them.
    ///         </item>
    ///     </list>
    /// </remarks>
    public void SayPlayerKilled(GameSession gameSession)
    {
        ArgumentNullException.ThrowIfNull(gameSession);
        if (gameSession.GameSettings.GameStyle != GameStyle.Extended)
            return;

        var isEveryPlayerOut = gameSession.IsTwoPlayer() && !gameSession.AnyPlayerSlotHasLives();
        _sayBerzerkWords(HumanoidVoiceSetting, SpeechPriority.Important, isEveryPlayerOut ? BerzerkSpeech.GotTheHumanoids : BerzerkSpeech.GotTheHumanoid);
        _sayBerzerkWords(IntruderVoiceSetting, SpeechPriority.Important, isEveryPlayerOut ? BerzerkSpeech.GotTheIntruders : BerzerkSpeech.GotTheIntruder);
    }

    /// <summary>
    ///     Moves the taunts on by one tick. Says CHICKEN, FIGHT LIKE A ROBOT when half the robots are gone and the players have been
    ///     idle for long enough. On each whole second, while the robots are allowed to taunt, counts the talk timer down; when it reaches 0, starts it again and
    ///     says a sentence at a random pitch and volume.
    /// </summary>
    /// <param name="gameSession">The game, which says the game mode and who is a chicken.</param>
    /// <param name="playField">The field being played.</param>
    /// <remarks>
    ///     Original source: <c>berzerk.asm</c> <c>GENERATE_ROBOT_SPEECH</c>, which leaves at once while the voice is talking
    ///     (<c>VOICE_PC</c> is set), so the timer only counts the seconds the voice is quiet. Disassembly: <c>$2B97</c> to
    ///     <c>$2BAB</c>.
    /// </remarks>
    public void Tick(GameSession gameSession, PlayField playField)
    {
        CountIdleTick(playField);
        SayFightLikeARobotIfDue(gameSession, playField);
        if (++_ticksSinceSecond < ArcadeClock.PortTicksPerSecond)
            return;

        _ticksSinceSecond = 0;
        if (!IsAllowedToTaunt(playField))
            return;

        if (--_talkTimerSeconds > 0)
            return;

        SayTaunt(GetRandomSentence(gameSession, playField));
    }

    /// <summary>
    ///     Gets the voice for a sentence, picked at random as Berzerk picks it: any pitch from
    ///     <see cref="BerzerkVoice.MinimumPitch" /> (deepest and slowest) to <see cref="BerzerkVoice.MaximumPitch" /> (highest
    ///     and quickest), and any volume from 4 to <see cref="BerzerkVoice.MaximumVolume" />, each as likely as the others.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>
    ///             Original source: the author's Berzerk disassembly, <c>berzerk.asm</c> <c>GENERATE_ROBOT_SPEECH</c>: the
    ///             sentence's control byte is a random number <c>AND $1F / OR $60</c> (<see cref="BerzerkVoiceSetting" />).
    ///         </item>
    ///         <item>Disassembly: <c>$2BAF</c> to <c>$2BB6</c>.</item>
    ///     </list>
    /// </remarks>
    private BerzerkVoiceSetting GetRandomVoiceSetting()
    {
        var controlByte = _random.Next(TauntControlByteRandomRange) | TauntControlByteFixedBits;
        return BerzerkVoiceSetting.CreateFromControlByte(controlByte);
    }

    /// <summary>Counts a tick towards the players being idle. The count starts again whenever the robots may not move, as at the start of a life.</summary>
    /// <param name="playField">The field being played.</param>
    private void CountIdleTick(PlayField playField)
    {
        if (playField.RobotsFrozen())
            _playerIdleTimer.Restart();
        else
            _playerIdleTimer.Tick();
    }

    private void SayFightLikeARobotIfDue(GameSession gameSession, PlayField playField)
    {
        if (!IsFightLikeARobotDue(gameSession, playField))
            return;

        _playerIdleTimer.RecordTaunt();
        SayTaunt(IsTwoPlayersOnPlayfield(gameSession) ? BerzerkSpeech.ChickensFightLikeARobot : BerzerkSpeech.ChickenFightLikeARobot);
    }

    /// <summary>
    ///     Says whether it is time for CHICKEN, FIGHT LIKE A ROBOT: the players have been idle for long enough, at least half of
    ///     the wave's robots that can be killed are gone, and the robots are allowed to taunt.
    /// </summary>
    /// <param name="gameSession">The game, which remembers how many robots the wave started with.</param>
    /// <param name="playField">The field being played.</param>
    private bool IsFightLikeARobotDue(GameSession gameSession, PlayField playField)
    {
        return _playerIdleTimer.IsTauntDue() &&
               gameSession.GetCurrent().IsHalfTheWaveKilled(playField.RobotsThatCanBeKilledAtStart, playField.CountRobotsThatCanBeKilledLeft()) &&
               IsAllowedToTaunt(playField);
    }

    /// <summary>Says a taunt at a random pitch and volume, and starts the talk timer again for the next one.</summary>
    /// <param name="sentence">The taunt's words.</param>
    private void SayTaunt(IReadOnlyList<BerzerkWord> sentence)
    {
        _talkTimerSeconds = GetRandomTalkTimerSeconds();
        _sayBerzerkWords(GetRandomVoiceSetting(), SpeechPriority.Normal, sentence);
    }

    /// <summary>Gets the sentences about the players: for one player or two on the field, and for a chicken or not.</summary>
    /// <param name="gameSession">The game.</param>
    /// <param name="playField">The field being played.</param>
    private static IReadOnlyList<IReadOnlyList<BerzerkWord>> GetPlayerSentences(GameSession gameSession, PlayField playField)
    {
        var isChickenTaunted = IsChickenTaunted(gameSession, playField);
        if (IsTwoPlayersOnPlayfield(gameSession))
            return isChickenTaunted ? BerzerkSpeech.TwoPlayersChickenSentences : BerzerkSpeech.TwoPlayersSentences;

        return isChickenTaunted ? BerzerkSpeech.OnePlayerChickenSentences : BerzerkSpeech.OnePlayerSentences;
    }

    /// <summary>
    ///     Says whether the robots taunt a chicken: the whole family has been lost in this wave; or, with two players on the
    ///     field at once, either of them is a chicken; or the current player is.
    /// </summary>
    /// <param name="gameSession">The game.</param>
    /// <param name="playField">The field being played.</param>
    private static bool IsChickenTaunted(GameSession gameSession, PlayField playField)
    {
        if (IsWholeFamilyLost(gameSession, playField))
            return true;

        if (IsTwoPlayersOnPlayfield(gameSession))
            return gameSession.PlayerSlots.Any(playerSlot => playerSlot.IsChicken);

        return gameSession.GetCurrent().IsChicken;
    }

    /// <summary>
    ///     Says whether the whole family has been lost in this wave: there was one, no one in it is left alive, and none of it was
    ///     rescued. Whoever is playing is then sure to be a chicken when the wave ends.
    /// </summary>
    /// <param name="gameSession">The game.</param>
    /// <param name="playField">The field being played.</param>
    private static bool IsWholeFamilyLost(GameSession gameSession, PlayField playField)
    {
        return !playField.PlayfieldEntities.FamilyList.AnyAlive() &&
               gameSession.GetCurrent().IsNoOneRescuedSoFar(playField.FamilyCountAtStart, playField.GetRescuedFamilyCount());
    }

    /// <summary>Says whether a family member is on the field with at least one hulk or brain.</summary>
    /// <param name="playField">The field being played.</param>
    private static bool IsFamilyWithHulksOrBrains(PlayField playField)
    {
        var playfieldEntities = playField.PlayfieldEntities;
        return playfieldEntities.FamilyList.AnyAlive() &&
               (playfieldEntities.Hulks.AnyAlive() || playfieldEntities.Brains.AnyAlive());
    }

    /// <summary>
    ///     Says whether two players are on the field at once: a two-player simultaneous game in which both players still
    ///     have lives. When only one is left, the robots taunt that one player alone.
    /// </summary>
    /// <param name="gameSession">The game.</param>
    private static bool IsTwoPlayersOnPlayfield(GameSession gameSession)
    {
        return gameSession.GameMode == GameMode.TwoPlayerSimultaneous &&
               gameSession.PlayerSlots.All(playerSlot => playerSlot.HasLives());
    }
}
