using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace GlassWidgets.Windows.Features.Text;

/// <summary>
/// How busy the graphics card is and how fast the processor runs, from Windows' own counters (the ones Task Manager shows).
/// One question for all of it, a few milliseconds each time. Not for more than one thread at once.
/// </summary>
internal sealed class PcCounters : IDisposable
{
    private IntPtr _query, _gpu, _speed, _base;

    public PcCounters()
    {
        if (PdhOpenQuery(null, 0, out _query) != 0) { _query = 0; return; }
        // The English names work in every language of Windows.
        IntPtr Add(string path) => PdhAddEnglishCounter(_query, path, 0, out var c) == 0 ? c : 0;
        _gpu = Add(@"\GPU Engine(*)\Utilization Percentage");
        _speed = Add(@"\Processor Information(_Total)\% Processor Performance");
        _base = Add(@"\Processor Information(_Total)\Processor Frequency");
        PdhCollectQueryData(_query);
    }

    /// <summary>Since the last time it was asked. Null for what this PC doesn't say.</summary>
    public (double? Gpu, double? Ghz) Read()
    {
        if (_query == 0 || PdhCollectQueryData(_query) != 0) return (null, null);
        var gpu = Every(_gpu);
        double? ghz = One(_base) is > 0 and var mhz ? mhz * (One(_speed) is > 0 and var percent ? percent / 100 : 1) / 1000 : null;
        return (gpu == null ? null : Busiest(gpu), ghz);
    }

    /// <summary>
    /// There's a counter for each program on each engine ("pid_8_luid_0x0_0x1_phys_0_eng_3_engtype_3D"). Programs on one engine
    /// add up, and the busiest engine is what Task Manager calls the load. 0 to 1.
    /// </summary>
    internal static double Busiest(IEnumerable<(string Name, double Percent)> all) =>
        Math.Clamp(all.GroupBy(c => c.Name.IndexOf("luid", StringComparison.Ordinal) is > 0 and var i ? c.Name[i..] : c.Name).Select(g => g.Sum(c => c.Percent)).DefaultIfEmpty(0).Max() / 100, 0, 1);

    private static double? One(IntPtr counter) => counter != 0 && PdhGetFormattedCounterValue(counter, Plain, out _, out var v) == 0 && v.Status <= 1 ? v.Value : null;

    private static List<(string, double)>? Every(IntPtr counter)
    {
        uint size = 0, count = 0;
        if (counter == 0 || PdhGetFormattedCounterArray(counter, Plain, ref size, ref count, 0) != MoreData || size == 0) return null;
        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            if (PdhGetFormattedCounterArray(counter, Plain, ref size, ref count, buffer) != 0) return null;
            var found = new List<(string, double)>();
            var step = Marshal.SizeOf<Item>();
            for (var i = 0; i < count; i++)
            {
                var item = Marshal.PtrToStructure<Item>(buffer + i * step);
                if (item.Value.Status <= 1 && Marshal.PtrToStringUni(item.Name) is { } name) found.Add((name, item.Value.Value));
            }
            return found;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    public void Dispose() { if (_query != 0) PdhCloseQuery(_query); _query = 0; }

    // ---- pdh.dll

    /// <summary>As a double, and not cut at 100: a processor in turbo runs above its base speed.</summary>
    private const uint Plain = 0x00000200 | 0x00008000, MoreData = 0x800007D2;
    [StructLayout(LayoutKind.Sequential)] private struct Value1 { public uint Status; public double Value; }
    [StructLayout(LayoutKind.Sequential)] private struct Item { public IntPtr Name; public Value1 Value; }
    [DllImport("pdh.dll", EntryPoint = "PdhOpenQueryW", CharSet = CharSet.Unicode)] private static extern uint PdhOpenQuery(string? source, IntPtr user, out IntPtr query);
    [DllImport("pdh.dll", EntryPoint = "PdhAddEnglishCounterW", CharSet = CharSet.Unicode)] private static extern uint PdhAddEnglishCounter(IntPtr query, string path, IntPtr user, out IntPtr counter);
    [DllImport("pdh.dll")] private static extern uint PdhCollectQueryData(IntPtr query);
    [DllImport("pdh.dll")] private static extern uint PdhCloseQuery(IntPtr query);
    [DllImport("pdh.dll")] private static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, out uint type, out Value1 value);
    [DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW")] private static extern uint PdhGetFormattedCounterArray(IntPtr counter, uint format, ref uint size, ref uint count, IntPtr items);
}
