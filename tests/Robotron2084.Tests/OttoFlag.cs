namespace Robotron2084.Tests;

/// <summary>Whether the game was built with the <c>OTTO</c> compilation flag, which lets the EvilOttos in through the doors (D-120).</summary>
public static class OttoFlag
{
    /// <summary>Why a test that needs an EvilOtto to come in is skipped.</summary>
    public const string NotDefinedReason = "The EvilOttos only come in when OTTO is defined (docs/technical/technical-details.md).";

    /// <summary>Why the test that no EvilOtto comes in is skipped.</summary>
    public const string DefinedReason = "The EvilOttos come in, because OTTO is defined.";

    /// <summary>Whether the flag is defined. Every project gets its flags from the same file, so the game and the tests agree.</summary>
    public static bool IsDefined
    {
        get
        {
#if OTTO
            return true;
#else
            return false;
#endif
        }
    }
}
