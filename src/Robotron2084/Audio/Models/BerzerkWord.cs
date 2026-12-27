namespace Robotron2084.Audio.Models;

/// <summary>A word the Berzerk robot can say, or a pause between words.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Each word's number is its word number on the Berzerk speech chip (MAME <c>berzerk.cpp</c>; the Berzerk
///             disassembly's speech table). Its sample is the file of the same name in <c>Content/Speech/Berzerk/</c>.
///         </item>
///         <item>
///             <see cref="Humanoids" />, <see cref="Humans" />, <see cref="Intruders" />, <see cref="Chickens" />,
///             <see cref="Human" />, the numbers from <see cref="One" /> to <see cref="Ten" />, <see cref="Bonus" />,
///             <see cref="Wave" /> and <see cref="Pause" /> are not on the chip. They are port additions: samples of their own, and a short silence between two words
///             (<see cref="BerzerkVoice.PauseTicks" />). <c>tools/encode-berzerk-word.py</c> made the numbers, "BONUS" and "WAVE".
///         </item>
///         <item>"THERE" is also the robot's "THEIR": the chip has one word for both.</item>
///     </list>
/// </remarks>
// ReSharper disable UnusedMember.Global
public enum BerzerkWord
{
    /// <summary>"HELP". On the chip, but the game never says it.</summary>
    Help = 0x00,

    /// <summary>"KILL".</summary>
    Kill = 0x01,

    /// <summary>"ATTACK".</summary>
    Attack = 0x02,

    /// <summary>"CHARGE".</summary>
    Charge = 0x03,

    /// <summary>"GOT".</summary>
    Got = 0x04,

    /// <summary>"SHOOT".</summary>
    Shoot = 0x05,

    /// <summary>"GET".</summary>
    Get = 0x06,

    /// <summary>"IS".</summary>
    Is = 0x07,

    /// <summary>"ALERT".</summary>
    Alert = 0x08,

    /// <summary>"DETECTED".</summary>
    Detected = 0x09,

    /// <summary>"THE".</summary>
    The = 0x0A,

    /// <summary>"IN".</summary>
    In = 0x0B,

    /// <summary>"IT".</summary>
    It = 0x0C,

    /// <summary>"THERE", which is also "THEIR".</summary>
    There = 0x0D,

    /// <summary>"WHERE".</summary>
    Where = 0x0E,

    /// <summary>"HUMANOID".</summary>
    Humanoid = 0x0F,

    /// <summary>"COINS".</summary>
    Coins = 0x10,

    /// <summary>"POCKET".</summary>
    Pocket = 0x11,

    /// <summary>"INTRUDER".</summary>
    Intruder = 0x12,

    /// <summary>"NO".</summary>
    No = 0x13,

    /// <summary>"ESCAPE".</summary>
    Escape = 0x14,

    /// <summary>"DESTROY".</summary>
    Destroy = 0x15,

    /// <summary>"MUST".</summary>
    Must = 0x16,

    /// <summary>"NOT".</summary>
    Not = 0x17,

    /// <summary>"CHICKEN".</summary>
    Chicken = 0x18,

    /// <summary>"FIGHT".</summary>
    Fight = 0x19,

    /// <summary>"LIKE".</summary>
    Like = 0x1A,

    /// <summary>"A".</summary>
    A = 0x1B,

    /// <summary>"ROBOT".</summary>
    Robot = 0x1C,

    /// <summary>"HUMANOIDS". Not on the chip: a port addition, a sample of its own, not the chip's "HUMANOID" made plural.</summary>
    Humanoids = 0x20,

    /// <summary>"HUMANS". Not on the chip: a port addition, made from the chip's own "HUMAN" and "S".</summary>
    Humans = 0x21,

    /// <summary>
    ///     "INTRUDERS". Not on the chip: a port addition, the chip's "INTRUDER" followed by the chip's own "S", held a little
    ///     longer than the chip holds it.
    /// </summary>
    Intruders = 0x23,

    /// <summary>
    ///     "CHICKENS". Not on the chip: a port addition, the chip's "CHICKEN" followed by the chip's own "S", held a little
    ///     longer than the chip holds it.
    /// </summary>
    Chickens = 0x24,

    /// <summary>"HUMAN". Not on the chip: a port addition, the chip's own "HUMANOID" cut short after its "N".</summary>
    Human = 0x25,

    /// <summary>"ONE". Not on the chip: a port addition.</summary>
    One = 0x26,

    /// <summary>"TWO". Not on the chip: a port addition.</summary>
    Two = 0x27,

    /// <summary>"THREE". Not on the chip: a port addition.</summary>
    Three = 0x28,

    /// <summary>"FOUR". Not on the chip: a port addition.</summary>
    Four = 0x29,

    /// <summary>"FIVE". Not on the chip: a port addition.</summary>
    Five = 0x2A,

    /// <summary>"SIX". Not on the chip: a port addition.</summary>
    Six = 0x2B,

    /// <summary>"SEVEN". Not on the chip: a port addition.</summary>
    Seven = 0x2C,

    /// <summary>"EIGHT". Not on the chip: a port addition.</summary>
    Eight = 0x2D,

    /// <summary>"NINE". Not on the chip: a port addition.</summary>
    Nine = 0x2E,

    /// <summary>"TEN". Not on the chip: a port addition.</summary>
    Ten = 0x2F,

    /// <summary>"BONUS". Not on the chip: a port addition.</summary>
    Bonus = 0x30,

    /// <summary>"WAVE". Not on the chip: a port addition.</summary>
    Wave = 0x31,

    /// <summary>A short silence between two words. Not on the chip: a port addition.</summary>
    Pause = 0x40
}
// ReSharper restore UnusedMember.Global
