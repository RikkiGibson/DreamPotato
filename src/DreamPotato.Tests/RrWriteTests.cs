using DreamPotato.Core;

namespace DreamPotato.Tests;

public class RrWriteTests
{
    // VMU experiment 0101, physical batch 0007. Each row is one launch on
    // the undocked translucent blue VMU, starting from RR0–RR3 = 00 00 00 21.
    [Theory]
    [InlineData(0x022, 0x01, 0x5a, 0x5b, 0x5b)]
    [InlineData(0x168, 0x04, 0x00, 0x04, 0x00)]
    [InlineData(0x169, 0x01, 0x00, 0x01, 0x00)]
    [InlineData(0x16a, 0x01, 0x00, 0x01, 0x00)]
    [InlineData(0x16b, 0x08, 0x21, 0x29, 0x21)]
    public void SingleBitWriteMatchesUndockedReadbacks(ushort address, byte mask, byte before, byte attempted, byte readback)
    {
        var cpu = new Cpu();
        cpu.Reset();
        cpu.SFRs.Ie = new();
        cpu.SFRs.Psw = cpu.SFRs.Psw with { Rambk0 = true };
        cpu.Memory.Write(0x022, 0x5a);
        cpu.Memory.Write(0x16b, 0x21); // Seed the captured RR3 value with bit 3 clear.

        const byte delayIterations = 127;
        var mode = address < 0x100 ? AddressModeMask.Direct0 : AddressModeMask.Direct1;
        ReadOnlySpan<byte> instructions = [
            (byte)(OpcodeMask.LD | mode), (byte)address,
            OpcodeMask.XOR | AddressModeMask.Immediate, mask,
            (byte)(OpcodeMask.ST | mode), (byte)address,
            (byte)(OpcodeMask.LD | mode), (byte)address,
            OpcodeMask.MOV | AddressModeMask.Direct1, 0x03, delayIterations, // MOV #127,C
            OpcodeMask.DBNZ | AddressModeMask.Direct1, 0x03, 0xfd, // DBNZ C to itself
        ];
        instructions.CopyTo(cpu.ROM);

        AssertRrSweep();
        cpu.Step();
        Assert.Equal(before, cpu.SFRs.Acc);
        cpu.Step();
        Assert.Equal(attempted, cpu.SFRs.Acc);
        cpu.Step();
        cpu.Step();
        Assert.Equal(readback, cpu.SFRs.Acc);
        AssertRrSweep();

        cpu.Step();
        for (var i = 0; i < delayIterations; i++)
            cpu.Step();

        Assert.Equal(0, cpu.SFRs.C);
        Assert.Equal(instructions.Length, cpu.Pc);
        AssertRrSweep();

        void AssertRrSweep()
        {
            Assert.Equal(0x00, cpu.Memory.Read(0x168));
            Assert.Equal(0x00, cpu.Memory.Read(0x169));
            Assert.Equal(0x00, cpu.Memory.Read(0x16a));
            Assert.Equal(0x21, cpu.Memory.Read(0x16b));
        }
    }
}
