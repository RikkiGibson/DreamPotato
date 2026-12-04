using DreamPotato.Core;

namespace DreamPotato.Tests;

public class PowerControlTests
{
    // On hardware, PCON read back as 0xfc before HALT and in the wake handler.
    // Bits 7–2 read back as 1s regardless of the value written.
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

    [Theory]
    [InlineData(0x81, 0xcd)]
    [InlineData(0x01, 0x4d)]
    [InlineData(0xa1, 0xed)]
    public void OscillatorControlReadsReservedBitsHigh(byte control, byte readback)
    {
        var cpu = new Cpu();
        cpu.Memory.Write(0x10e, control);
        Assert.Equal(readback, cpu.Memory.Read(0x10e));
    }
}
