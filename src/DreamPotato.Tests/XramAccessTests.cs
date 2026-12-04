using DreamPotato.Core;

namespace DreamPotato.Tests;

public class XramAccessTests
{
    [Theory]
    [InlineData(0, 0x00)]
    [InlineData(1, 0x80)]
    public void LdReadsDisplayRegisters(byte bank, byte vccr)
    {
        var cpu = new Cpu();
        ReadOnlySpan<byte> instructions =
        [
            OpcodeMask.LD | AddressModeMask.Direct1, 0x25, // XBNK
            OpcodeMask.ST | AddressModeMask.Direct1, 0x25,
            OpcodeMask.LD | AddressModeMask.Direct1, 0x20, // MCR
            OpcodeMask.LD | AddressModeMask.Direct1, 0x27, // VCCR
        ];
        instructions.CopyTo(cpu.ROM);
        cpu.Memory.Write(0x125, bank);
        cpu.Memory.Write(0x120, 0x19);
        cpu.Memory.Write(0x127, vccr);

        cpu.Step();
        Assert.Equal(0xfc | bank, cpu.SFRs.Acc);
        cpu.Step();
        Assert.Equal(bank, cpu.SFRs.Xbnk);

        cpu.Step();
        Assert.Equal(0xff, cpu.SFRs.Acc);
        Assert.Equal(0x19, cpu.SFRs.Mcr);

        cpu.Step();
        Assert.Equal(0xff, cpu.SFRs.Acc);
        Assert.Equal(vccr, (byte)cpu.SFRs.Vccr);
    }

    [Theory]
    [InlineData(0, 0x00)]
    [InlineData(0, 0x80)]
    [InlineData(1, 0x00)]
    [InlineData(1, 0x80)]
    public void VccrGateControlsCpuAccess(byte bank, byte displayControl)
    {
        var cpu = new Cpu();
        ReadOnlySpan<byte> instructions =
        [
            OpcodeMask.MOV | AddressModeMask.Direct1, 0x27, (byte)(displayControl | 0x40),
            OpcodeMask.LD | AddressModeMask.Direct1, 0x82,
            OpcodeMask.LD | AddressModeMask.Indirect2,
            OpcodeMask.ST | AddressModeMask.Direct1, 0x82,
            OpcodeMask.INC | AddressModeMask.Direct1, 0x82,
            OpcodeMask.XCH | AddressModeMask.Indirect2,
            OpcodeMask.MOV | AddressModeMask.Direct1, 0x27, displayControl,
            OpcodeMask.LD | AddressModeMask.Direct1, 0x82,
        ];
        instructions.CopyTo(cpu.ROM);
        cpu.Memory.Write(0x002, 0x82); // R2 addresses 0x182
        cpu.Memory.Write(0x127, displayControl);
        cpu.Memory.Write(0x125, (byte)(bank ^ 1));
        cpu.Memory.Write(0x182, 0x59);
        cpu.Memory.Write(0x125, bank);
        cpu.Memory.Write(0x182, 0xa6);

        cpu.Step(); // Close the gate.
        cpu.Step(); // Direct LD immediately after closing.
        Assert.Equal(0xff, cpu.SFRs.Acc);
        cpu.Step(); // Indirect LD.
        Assert.Equal(0xff, cpu.SFRs.Acc);

        cpu.SFRs.Acc = 0xc7;
        cpu.Step(); // Direct ST.
        cpu.Step(); // Direct INC.
        cpu.Step(); // Indirect XCH.
        Assert.Equal(0xff, cpu.SFRs.Acc);

        cpu.Step(); // Reopen the gate.
        cpu.Step(); // Read the stored byte immediately after reopening.
        Assert.Equal(0xa6, cpu.SFRs.Acc);
        Assert.Equal(0xff, cpu.Memory.Read(0x18c));

        cpu.Memory.Write(0x125, (byte)(bank ^ 1));
        Assert.Equal(0x59, cpu.Memory.Read(0x182));
    }
}
