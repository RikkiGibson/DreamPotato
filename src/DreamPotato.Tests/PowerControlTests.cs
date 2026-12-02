using DreamPotato.Core;

namespace DreamPotato.Tests;

public class PowerControlTests
{
    // Physical VMUs read PCON as FC when awake before and after the
    // measured timer wake. Bits 2–7 read high regardless of the write.
    [Theory]
    [InlineData(0x00)]
    [InlineData(0xfc)]
    public void UnusedPowerControlBitsReadHigh(byte value)
    {
        var cpu = new Cpu();
        ReadOnlySpan<byte> instructions = [
            OpcodeMask.MOV | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Pcon, value,
            OpcodeMask.LD | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Pcon,
        ];
        instructions.CopyTo(cpu.ROM);

        cpu.Step();
        cpu.Step();

        Assert.Equal(0xfc, cpu.SFRs.Acc);
    }
}
