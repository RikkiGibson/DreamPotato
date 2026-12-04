using DreamPotato.Core;
using DreamPotato.Core.SFRs;

namespace DreamPotato.Tests;

public class HoldModeTests
{
    // On a physical VMU, the half-second interrupt ran during HALT and
    // stopped during both timed HOLD waits.
    [Theory]
    [InlineData(0x01, 10_510, 21, true)]
    [InlineData(0x02, 30_680, 0, false)]
    [InlineData(0x02, 10_600, 0, false)]
    public void SleepClockTicksAndPort3Wake(byte sleepRequest, int durationMs, byte expectedTicks, bool retainOcrBits)
    {
        const ushort foreground = 0x0200;
        const ushort resume = foreground + 3;
        const byte halfSecondTicks = 0x20;
        const byte initialStackPointer = 0x7f;
        var cpu = new Cpu { DreamcastSlot = DreamcastSlot.Slot1, Pc = foreground };
        cpu.SFRs.Sp = initialStackPointer;
        cpu.SFRs.Ocr = new Ocr(0x81);
        cpu.SFRs.Isl = new Isl();
        cpu.SFRs.Btcr = new Btcr { CountEnable = true, Int0Enable = true };
        cpu.SFRs.Ip = new Ip { Port3 = true };
        cpu.SFRs.Ie = new Ie { MasterInterruptEnable = true };
        cpu.SFRs.P3 = new P3(0xff);
        cpu.SFRs.P3Int = new P3Int { Continuous = true, Enable = true };

        ReadOnlySpan<byte> foregroundCode = [
            OpcodeMask.MOV | AddressModeMask.Direct1, SpecialFunctionRegisterIds.Pcon, sleepRequest,
            OpcodeMask.BR, unchecked((byte)(foreground - (resume + 2))),
        ];
        foregroundCode.CopyTo(cpu.ROM.AsSpan(foreground));

        // Count each BT0 call without requiring a BIOS image.
        ReadOnlySpan<byte> clockHandler = [
            OpcodeMask.CLR1 | AddressModeMask.D8 | 1, SpecialFunctionRegisterIds.Btcr,
            OpcodeMask.INC | AddressModeMask.Direct0, halfSecondTicks,
            OpcodeMask.RETI,
        ];
        clockHandler.CopyTo(cpu.ROM.AsSpan(InterruptVectors.INT3_BT));

        Assert.True(cpu.SFRs.Ocr.ClockGeneratorControl);
        Assert.True(cpu.SFRs.Ocr.CFOscillatorControl);
        cpu.Step();
        cpu.Run(TimeSpan.FromMilliseconds(durationMs).Ticks);

        Assert.Equal(resume, cpu.Pc);
        Assert.Equal(expectedTicks, cpu.ReadRam(halfSecondTicks));
        Assert.Equal(sleepRequest, (byte)cpu.SFRs.Pcon & 0x03);

        cpu.SFRs.P3 = new P3(0xef);
        for (int step = 0; step < 4 && cpu.Pc != InterruptVectors.P3; step++)
            cpu.Step();

        Assert.Equal(InterruptVectors.P3, cpu.Pc);
        Assert.Equal(initialStackPointer + 2, cpu.SFRs.Sp);
        Assert.True(cpu.SFRs.P3Int.Source);
        Assert.Equal(0, (byte)cpu.SFRs.Pcon & 0x03);
        Assert.Equal(Oscillator.Rc, cpu.SFRs.Ocr.SystemClockSelector);
        Assert.Equal(retainOcrBits, cpu.SFRs.Ocr.ClockGeneratorControl);
        Assert.Equal(retainOcrBits, cpu.SFRs.Ocr.CFOscillatorControl);
        Assert.Equal(expectedTicks, cpu.ReadRam(halfSecondTicks));
    }

    [Fact]
    public void OnlyContinuousPort3InterruptWakesHold()
    {
        const ushort foreground = 0x0200;
        var cpu = new Cpu { Pc = foreground };
        cpu.SFRs.Sp = 0x7f;
        cpu.SFRs.Ie = new Ie { MasterInterruptEnable = true };
        cpu.SFRs.Ip = new Ip { T0H = true, Port3 = true };
        cpu.SFRs.T0Cnt = new T0Cnt { T0hIe = true, T0hOvf = true };
        cpu.SFRs.P3Int = new P3Int { Enable = true, Source = true };
        cpu.SFRs.Pcon = new Pcon { HoldMode = true };

        cpu.Step();
        cpu.Step();

        Assert.Equal(foreground, cpu.Pc);
        Assert.True(cpu.SFRs.Pcon.HoldMode);
        Assert.True(cpu.SFRs.T0Cnt.T0hOvf);

        cpu.SFRs.P3Int = cpu.SFRs.P3Int with { Continuous = true, Source = false };
        cpu.SFRs.P3 = new P3(0xef);
        cpu.Step();

        Assert.Equal(InterruptVectors.P3, cpu.Pc);
        Assert.Equal(0x81, cpu.SFRs.Sp);
        Assert.False(cpu.SFRs.Pcon.HoldMode);
        Assert.True(cpu.SFRs.T0Cnt.T0hOvf);
    }
}
