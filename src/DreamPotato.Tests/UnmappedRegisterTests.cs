using DreamPotato.Core;

namespace DreamPotato.Tests;

public class UnmappedRegisterTests
{
    [Theory]
    [InlineData(0x16)]
    [InlineData(0x17)]
    [InlineData(0x19)]
    [InlineData(0x1e)]
    [InlineData(0x1f)]
    public void UnusedTimerAddressesReadHigh(byte address)
    {
        var cpu = new Cpu();
        ReadOnlySpan<byte> instructions = [
            OpcodeMask.MOV | AddressModeMask.Direct1, address, 0x00,
            OpcodeMask.LD | AddressModeMask.Direct1, address,
        ];
        instructions.CopyTo(cpu.ROM);

        cpu.Step();
        cpu.Step();

        Assert.Equal(0xff, cpu.SFRs.Acc);
        Assert.Equal(0xff, cpu.Memory.Read((ushort)(0x100 + address), doSideEffects: false));
    }
}
