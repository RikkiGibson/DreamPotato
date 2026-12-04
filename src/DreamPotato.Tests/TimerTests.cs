using DreamPotato.Core;
using DreamPotato.Core.SFRs;
using Ids = DreamPotato.Core.SpecialFunctionRegisterIds;

namespace DreamPotato.Tests;

public class TimerTests
{
    [Fact]
    public void T0_ReloadWritesUpdateOnlyStoppedCounters()
    {
        var cpu = new Cpu();
        var sfrs = cpu.SFRs;
        sfrs.Write(Ids.T0Cnt, 0);

        // Physical VMU reload test 0082, run 2026-11-29-flash-d1-run-01, bytes 0–14.
        sfrs.Write(Ids.T0Lr, 0x24);
        sfrs.Write(Ids.T0Hr, 0x5a);
        Assert.Equal(0x24, sfrs.T0L);
        Assert.Equal(0x5a, sfrs.T0H);
        sfrs.Write(Ids.T0Hr, 0xb6);
        sfrs.Write(Ids.T0Lr, 0x81);
        Assert.Equal(0x81, sfrs.T0L);
        Assert.Equal(0xb6, sfrs.T0H);

        var control = new T0Cnt { T0Long = true, T0lRun = true, T0hRun = true };
        sfrs.Write(Ids.T0Cnt, (byte)control);
        sfrs.Write(Ids.T0Lr, 0xa4);
        sfrs.Write(Ids.T0Hr, 0x37);
        Assert.Equal(0x81, sfrs.T0L);
        Assert.Equal(0xb6, sfrs.T0H);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void T0_TickPreservesStoppedHighCounterUntilFirmwareWrite(bool longMode)
    {
        var cpu = new Cpu();
        var sfrs = cpu.SFRs;
        sfrs.T0Prr = 0xff;
        sfrs.T0Lr = 0x81;
        sfrs.T0Hr = 0x5a;
        sfrs.T0L = 0x30;
        sfrs.T0H = 0x20;
        var control = new T0Cnt { T0Long = longMode, T0lRun = true };
        cpu.T0Scale = sfrs.T0Prr;
        sfrs.T0Cnt = control;
        Assert.Equal(0x30, sfrs.T0L);
        Assert.Equal(0x20, sfrs.T0H);

        cpu.Step();
        Assert.Equal(0x31, sfrs.T0L);
        Assert.Equal(0x20, sfrs.T0H);

        sfrs.Write(Ids.T0Cnt, (byte)control);
        Assert.Equal(0x31, sfrs.T0L);
        Assert.Equal(0x5a, sfrs.T0H);
    }

    [Theory]
    [InlineData(0x12, 0x1300, 0xe0)]
    [InlineData(0xff, 0xfffc, 0xea)]
    public void T0_16BitTimerCarriesAndReloadsAtFullWrap(byte highReload, int expectedCount, byte expectedControl)
    {
        var cpu = new Cpu();
        var sfrs = cpu.SFRs;
        sfrs.T0Prr = 0xff;
        sfrs.T0Lr = 0xfc;
        sfrs.T0Hr = highReload;
        Assert.Equal(0xfc, sfrs.T0L);
        Assert.Equal(highReload, sfrs.T0H);

        var control = new T0Cnt { T0Long = true, T0lRun = true, T0hRun = true };
        sfrs.Write(Ids.T0Cnt, (byte)control);
        for (int i = 0; i < 3; i++)
            cpu.Step();
        Assert.Equal(0xff, sfrs.T0L);
        Assert.Equal(highReload, sfrs.T0H);
        Assert.Equal(0xe0, (byte)sfrs.T0Cnt);

        cpu.Step();
        Assert.Equal(expectedCount, (sfrs.T0H << 8) | sfrs.T0L);
        Assert.Equal(expectedControl, (byte)sfrs.T0Cnt);
    }

    [Fact]
    public void T0_8BitCountersKeepSeparateReloadsAndFlags()
    {
        var cpu = new Cpu();
        var sfrs = cpu.SFRs;
        sfrs.T0Prr = 0xfe;
        sfrs.T0Lr = 0xff;
        sfrs.T0Hr = 0xfe;
        var control = new T0Cnt { T0lRun = true, T0hRun = true };
        sfrs.Write(Ids.T0Cnt, (byte)control);

        cpu.Step();
        Assert.Equal(0xc0, (byte)sfrs.T0Cnt);
        cpu.Step();
        Assert.Equal(0xff, sfrs.T0L);
        Assert.Equal(0xff, sfrs.T0H);
        Assert.Equal(0xc2, (byte)sfrs.T0Cnt);

        cpu.Step();
        cpu.Step();
        Assert.Equal(0xff, sfrs.T0L);
        Assert.Equal(0xfe, sfrs.T0H);
        Assert.Equal(0xca, (byte)sfrs.T0Cnt);
    }

    [Fact]
    public void T0_16BitWrapDeliversHighInterruptWhenEnabled()
    {
        var cpu = new Cpu { DreamcastSlot = DreamcastSlot.Slot1, Pc = 0x0200 };
        var sfrs = cpu.SFRs;
        sfrs.Sp = 0x81;
        sfrs.Ie = new Ie { MasterInterruptEnable = true };
        sfrs.T0Prr = 0xff;
        sfrs.T0Lr = 0xfc;
        sfrs.T0Hr = 0xff;
        var control = new T0Cnt
        {
            T0Long = true,
            T0lRun = true,
            T0hRun = true,
            T0hIe = true,
        };
        sfrs.Write(Ids.T0Cnt, (byte)control);

        for (int i = 0; i < 4; i++)
            cpu.Step();
        Assert.Equal((byte)(control with { T0lOvf = true, T0hOvf = true }), (byte)sfrs.T0Cnt);

        cpu.Step();
        Assert.Equal(InterruptVectors.T0H, cpu.Pc);
    }
}
