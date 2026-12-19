namespace Robotron2084.Audio.Models;

/// <summary>A word the Berzerk robot can say, or a pause between words.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>
///             Each word's number is its word number on the Berzerk speech chip (MAME <c>berzerk.cpp</c>; the Berzerk
///             disassembly's speech table). Its sample is the file of the same name in <c>Content/Speech/Berzerk/</c>.
///         </item>
///         <item>
///             <see cref="Humanoids" />, <see cref="Humans" />, <see cref="Family" />, <see cref="Intruders" />,
///             <see cref="Chickens" />, <see cref="Human" /> and <see cref="Pause" /> are not on the chip. They are port
///             additions: six samples of their own, and a short silence between two words (<see cref="BerzerkVoice.PauseTicks" />).
///         </item>
///         <item>"THERE" is also the robot's "THEIR": the chip has one word for both.</item>
///     </list>
/// </remarks>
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

    /// <summary>"FAMILY". Not on the chip: a port addition, made in the same way as the chip's words. The game never says it.</summary>
    Family = 0x22,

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

    /// <summary>A short silence between two words. Not on the chip: a port addition.</summary>
    Pause = 0x40
}
