using System.IO.Compression;

using DreamPotato.Core;

namespace DreamPotato.Tests;

public class XramTests
{
    [Theory]
    [InlineData(0x18b, 0xa5)]
    [InlineData(0x18c, 0xff)]
    [InlineData(0x18f, 0xff)]
    [InlineData(0x190, 0xa5)]
    [InlineData(0x19b, 0xa5)]
    [InlineData(0x19c, 0xff)]
    [InlineData(0x1a3, 0xa5)]
    [InlineData(0x1a4, 0xff)]
    [InlineData(0x1b3, 0xa5)]
    [InlineData(0x1b4, 0xff)]
    [InlineData(0x1ff, 0xff)]
    public void Bank2DecodesSparseAddresses(ushort address, byte expected)
    {
        var cpu = new Cpu();
        cpu.SFRs.Xbnk = 2;
        ReadOnlySpan<byte> instructions = [
            OpcodeMask.MOV | AddressModeMask.Direct1, (byte)address, 0xa5,
            OpcodeMask.LD | AddressModeMask.Direct1, (byte)address,
        ];
        instructions.CopyTo(cpu.ROM);

        cpu.Step();
        cpu.Step();

        Assert.Equal(expected, cpu.SFRs.Acc);
    }

    [Fact]
    public void WriteToBank2KeepsNeighborsAndOtherBanks()
    {
        var cpu = new Cpu();
        var memory = cpu.Memory;
        cpu.SFRs.Xbnk = 0;
        memory.Write(0x190, 0x52);
        cpu.SFRs.Xbnk = 1;
        memory.Write(0x190, 0x24);
        cpu.SFRs.Xbnk = 2;
        memory.Write(0x191, 0x34);
        memory.Write(0x190, 0xc2);

        Assert.Equal(0xff, memory.Read(0x18f));
        Assert.Equal(0xc2, memory.Read(0x190));
        Assert.Equal(0x34, memory.Read(0x191));
        cpu.SFRs.Xbnk = 1;
        Assert.Equal(0x24, memory.Read(0x190));
        cpu.SFRs.Xbnk = 0;
        Assert.Equal(0x52, memory.Read(0x190));
    }

    [Fact]
    public void LoadV6StateMigratesXramAndAccumulatorParity()
    {
        // CpuState.bin was written by the V6 serializer at 4dce825, with blank
        // ROM and flash. Its saved PSW has P clear despite the odd ACC value.
        var path = Path.Combine(AppContext.BaseDirectory, "TestSource", "legacy-xram-v6.dpstate");
        var loaded = new Vmu { DreamcastSlot = DreamcastSlot.Slot1 };
        var cpu = loaded._cpu;
        cpu.SFRs.Xbnk = 2;
        cpu.Memory.Write(0x186, 0x7b);
        cpu.Memory.Write(0x1b3, 0xef);

        var result = loaded.LoadStateFromPath(path, saveOopsFile: false);

        Assert.True(result.success, result.error);
        Assert.Equal(0x10, cpu.Memory.Read(0x182));
        Assert.Equal(0x61, cpu.Memory.Read(0x185));
        Assert.Equal(0x00, cpu.Memory.Read(0x186));
        Assert.Equal(0x00, cpu.Memory.Read(0x1b3));
        Assert.Equal(0xc4, cpu.Memory.Direct_AccessWorkRam()[0x1ff]);
        Assert.Equal(0x4321, cpu.Pc);
        Assert.Equal(0x80, cpu.SFRs.Acc);
        Assert.True(cpu.SFRs.Psw.P);
    }

    [Fact]
    public void SaveAndLoadV7StatePreservesExpandedXramAndFollowingFields()
    {
        var source = new Vmu()._cpu;
        source.SFRs.Xbnk = 2;
        source.Memory.Write(0x182, 0x10);
        source.Memory.Write(0x185, 0x61);
        source.Memory.Write(0x1b3, 0x7b);
        source.Memory.Direct_WriteWorkRam(0x1ff, 0xc4);
        source.Pc = 0x4321;

        var path = Path.GetTempFileName();
        try
        {
            using (var stream = File.Create(path))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                archive.Comment = Vmu.SaveStateHeaderMessage;
                using var entry = archive.CreateEntry(Vmu.SaveState_CpuStateFile).Open();
                source.SaveState(entry);
            }

            var loaded = new Vmu { DreamcastSlot = DreamcastSlot.Slot1 };
            loaded._cpu.SFRs.Xbnk = 2;
            loaded._cpu.Memory.Write(0x1b3, 0xef);

            var result = loaded.LoadStateFromPath(path, saveOopsFile: false);

            Assert.True(result.success, result.error);
            Assert.Equal(0x10, loaded._cpu.Memory.Read(0x182));
            Assert.Equal(0x61, loaded._cpu.Memory.Read(0x185));
            Assert.Equal(0x7b, loaded._cpu.Memory.Read(0x1b3));
            Assert.Equal(0xc4, loaded._cpu.Memory.Direct_AccessWorkRam()[0x1ff]);
            Assert.Equal(0x4321, loaded._cpu.Pc);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
