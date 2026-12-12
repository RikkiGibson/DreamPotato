using DreamPotato.Core;

namespace DreamPotato.Tests;

public class WorkRamTests
{
    [Fact]
    public void StoreAndLoadSingleValue()
    {
        var cpu = new Cpu();
        cpu.Memory.Direct_WriteWorkRam(0x11f, 0x40);
        cpu.SFRs.Vrmad1 = 0x1f;
        cpu.SFRs.Vrmad2 = 1;

        ReadOnlySpan<byte> instructions = [
            OpcodeMask.LD | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Vtrbf,
            OpcodeMask.MOV | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Vtrbf, 0x01,
            OpcodeMask.LD | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Vtrbf,
        ];

        instructions.CopyTo(cpu.CurrentInstructionBank);
        cpu.Step();
        Assert.Equal(0x40, cpu.SFRs.Acc);

        cpu.Step();
        cpu.Step();
        Assert.Equal(0x01, cpu.SFRs.Acc);
    }

    [Fact]
    public void StoreAndLoadSingleValue_WrongAddress()
    {
        var cpu = new Cpu();
        cpu.Memory.Direct_WriteWorkRam(0x11f, 0x40);
        cpu.SFRs.Vrmad1 = 0x10;
        cpu.SFRs.Vrmad2 = 1;

        ReadOnlySpan<byte> instructions = [
            OpcodeMask.LD | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Vtrbf,
            OpcodeMask.MOV | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Vtrbf, 0x01,
            OpcodeMask.LD | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Vtrbf,
        ];

        instructions.CopyTo(cpu.CurrentInstructionBank);
        cpu.Step();
        Assert.Equal(0, cpu.SFRs.Acc);

        cpu.Step();
        cpu.Step();
        Assert.Equal(1, cpu.SFRs.Acc);
    }

    [Fact]
    public void StoreAndLoadMultipleValues()
    {
        var cpu = new Cpu();
        cpu.Memory.Direct_WriteWorkRam(0x110, 0x20);
        cpu.Memory.Direct_WriteWorkRam(0x111, 0x40);
        cpu.SFRs.Vrmad1 = 0x10;
        cpu.SFRs.Vrmad2 = 1;

        ReadOnlySpan<byte> instructions = [
            OpcodeMask.LD | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Vtrbf,
            OpcodeMask.INC | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Vrmad1,
            OpcodeMask.LD | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Vtrbf,
        ];

        instructions.CopyTo(cpu.CurrentInstructionBank);
        cpu.Step();
        Assert.Equal(0x20, cpu.SFRs.Acc);

        cpu.Step();
        cpu.Step();
        Assert.Equal(0x40, cpu.SFRs.Acc);
    }

    [Fact]
    public void AutoIncrementRead()
    {
        var cpu = new Cpu();
        cpu.Memory.Direct_WriteWorkRam(0x110, 0x20);
        cpu.Memory.Direct_WriteWorkRam(0x111, 0x40);
        cpu.SFRs.Vrmad1 = 0x10;
        cpu.SFRs.Vrmad2 = 1;
        cpu.SFRs.Vsel = cpu.SFRs.Vsel with { Ince = true };

        ReadOnlySpan<byte> instructions = [
            OpcodeMask.LD | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Vtrbf,
            OpcodeMask.LD | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Vtrbf,
        ];

        instructions.CopyTo(cpu.CurrentInstructionBank);
        cpu.Step();
        Assert.Equal(0x20, cpu.SFRs.Acc);

        cpu.Step();
        Assert.Equal(0x40, cpu.SFRs.Acc);
    }

    [Theory]
    [InlineData(OpcodeMask.INC | AddressModeMask.Direct1, 0x0ff, 0xa5, 0xa6)]
    [InlineData(OpcodeMask.DEC | AddressModeMask.Direct1, 0x1ff, 0xa5, 0xa4)]
    [InlineData(OpcodeMask.DBNZ | AddressModeMask.Direct1, 0x1ff, 0x02, 0x01)]
    [InlineData(OpcodeMask.SET1 | AddressModeMask.D8 | 7, 0x0ff, 0x35, 0xb5)]
    [InlineData(OpcodeMask.CLR1 | AddressModeMask.D8 | 7, 0x1ff, 0xb5, 0x35)]
    [InlineData(OpcodeMask.NOT1 | AddressModeMask.D8 | 3, 0x1ff, 0xad, 0xa5)]
    [InlineData(OpcodeMask.XCH | AddressModeMask.Direct1, 0x0ff, 0xa5, 0xc7)]
    public void ReadModifyWriteAdvancesOnce(byte opcode, int start, byte initial, byte expected)
    {
        var cpu = new Cpu();
        int next = (start + 1) & 0x1ff;
        cpu.Memory.Direct_WriteWorkRam(start, initial);
        cpu.Memory.Direct_WriteWorkRam(next, 0x6b);
        cpu.SFRs.Vrmad1 = (byte)start;
        cpu.SFRs.Vrmad2 = (byte)(start >> 8);
        cpu.SFRs.Vsel = cpu.SFRs.Vsel with { Ince = true };
        cpu.SFRs.Acc = 0xc7;
        cpu.ROM[0] = opcode;
        cpu.ROM[1] = SpecialFunctionRegisterIds.Vtrbf;
        cpu.ROM[2] = 2;

        cpu.Step();

        Assert.Equal(expected, cpu.Memory.Direct_AccessWorkRam()[start]);
        Assert.Equal(0x6b, cpu.Memory.Direct_AccessWorkRam()[next]);
        Assert.Equal((byte)next, cpu.SFRs.Vrmad1);
        Assert.Equal(0xfe | (next >> 8), cpu.SFRs.Vrmad2);
        if (opcode == (OpcodeMask.XCH | AddressModeMask.Direct1))
            Assert.Equal(initial, cpu.SFRs.Acc);
    }

    [Theory]
    [InlineData(0x0ff, 0, true, 0xa5, 0x5b, 0xa5, 0x5a, true)]
    [InlineData(0x0ff, 0, true, 0xa4, 0x5b, 0xa4, 0x5b, false)]
    [InlineData(0x1ff, 3, true, 0xad, 0x6d, 0xad, 0x65, true)]
    [InlineData(0x1ff, 7, true, 0x35, 0xeb, 0x35, 0xeb, false)]
    [InlineData(0x1ff, 7, false, 0xb5, 0xeb, 0x35, 0xeb, true)]
    public void BpcTestsOriginalByteAndClearsAtTheNewCursor(
        int start, byte bit, bool increment, byte first, byte second,
        byte expectedFirst, byte expectedSecond, bool taken)
    {
        var cpu = new Cpu();
        int next = (start + 1) & 0x1ff;
        int end = increment ? (start + 2) & 0x1ff : start;
        cpu.Memory.Direct_WriteWorkRam(start, first);
        cpu.Memory.Direct_WriteWorkRam(next, second);
        cpu.SFRs.Vrmad1 = (byte)start;
        cpu.SFRs.Vrmad2 = (byte)(start >> 8);
        cpu.SFRs.Vsel = cpu.SFRs.Vsel with { Ince = increment };
        cpu.ROM[0] = (byte)(OpcodeMask.BPC | AddressModeMask.D8 | bit);
        cpu.ROM[1] = SpecialFunctionRegisterIds.Vtrbf;
        cpu.ROM[2] = 2;

        cpu.Step();

        Assert.Equal(taken ? 5 : 3, cpu.Pc);
        Assert.Equal(expectedFirst, cpu.Memory.Direct_AccessWorkRam()[start]);
        Assert.Equal(expectedSecond, cpu.Memory.Direct_AccessWorkRam()[next]);
        Assert.Equal((byte)end, cpu.SFRs.Vrmad1);
        Assert.Equal(0xfe | (end >> 8), cpu.SFRs.Vrmad2);
    }
}
