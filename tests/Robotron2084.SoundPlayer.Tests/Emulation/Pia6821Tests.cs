using Robotron2084.SoundPlayer.Emulation;
using Xunit;

namespace Robotron2084.SoundPlayer.Tests.Emulation;

public class Pia6821Tests
{
    /// <summary>The sound ROM's own port B set-up: CB1 interrupt enabled, rising edge, data register selected.</summary>
    private const byte SoundRomControlB = 0x37;

    [Fact]
    public void AFallingCb1_DoesNothing_WhenTheChipIsSetForRisingEdges()
    {
        var pia6821 = new Pia6821();
        pia6821.SetCb1(true);
        pia6821.WriteRegister(3, SoundRomControlB);

        pia6821.SetCb1(false);

        Assert.False(pia6821.IsInterruptRequested);
    }

    [Fact]
    public void ARisingCb1_RequestsAnInterrupt_WhenTheChipIsSetForRisingEdges()
    {
        var pia6821 = new Pia6821();
        pia6821.WriteRegister(3, SoundRomControlB);

        pia6821.SetCb1(true);

        Assert.True(pia6821.IsInterruptRequested);
    }

    [Fact]
    public void PortA_ShowsTheWrittenValueOnOutputPins_AndHighOnInputPins()
    {
        var pia6821 = new Pia6821();
        pia6821.WriteRegister(0, 0x0F); // direction register: low four pins are outputs
        pia6821.WriteRegister(1, 0x04); // select the data register
        pia6821.WriteRegister(0, 0x05);

        Assert.Equal(0xF5, pia6821.PortAPins);
    }

    [Fact]
    public void ReadingPortB_ClearsTheInterrupt_AndReturnsTheInputPins()
    {
        var pia6821 = new Pia6821();
        pia6821.WriteRegister(3, SoundRomControlB);
        pia6821.SetPortBInput(0xDA);
        pia6821.SetCb1(true);

        var value = pia6821.ReadRegister(2);

        Assert.Equal(0xDA, value);
        Assert.False(pia6821.IsInterruptRequested);
    }
}
