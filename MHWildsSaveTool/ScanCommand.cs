using System.Buffers.Binary;

namespace MHWildsSaveTool;

/// <summary>
/// Searches a raw dump for a known sequence of integer values. Knowing the 14 weapon usage
/// counters displayed in game is enough to locate the whole table in one shot, without having
/// to diff two dumps.
/// </summary>
internal static class ScanCommand
{
    private static readonly int[] DefaultWidths = [4, 2, 1];

    public static int Run(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("scan: missing <dump.bin> argument.");
            return 1;
        }

        byte[] data = File.ReadAllBytes(args[0]);

        string? valuesText = Args.GetOption(args, "--values");

        if (valuesText == null)
        {
            Console.Error.WriteLine("scan: missing --values <v1,v2,...> argument.");
            return 1;
        }

        long[] values = [.. valuesText
            .Split([',', ' ', ';', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Select(long.Parse)];

        int[] widths = Args.GetOption(args, "--width") is string w ? [int.Parse(w)] : DefaultWidths;
        int context = int.Parse(Args.GetOption(args, "--context") ?? "16");

        Console.WriteLine($"dump  : {args[0]} ({data.Length:N0} bytes)");
        Console.WriteLine($"values: {values.Length} value(s): {string.Join(", ", values)}");
        Console.WriteLine();

        if (args.Contains("--unordered"))
            return ReportUnordered(data, values, widths, context);

        int maxStride = int.Parse(Args.GetOption(args, "--max-stride") ?? "1024");

        bool anyHit = false;

        foreach (int width in widths)
        {
            // The values are searched contiguously first, then with a growing gap between each of
            // them, which catches tables of structures where each weapon holds its counter next to
            // unrelated fields.
            // Anchoring on the offsets holding the first value keeps the whole stride sweep cheap.
            int[] anchors = [.. Enumerable.Range(0, data.Length - width + 1)
                .Where(offset => Read(data, offset, width) == values[0])];

            Console.WriteLine($"{width}-byte values: {anchors.Length:N0} anchor(s), sweeping strides up to {maxStride}...");

            for (int stride = width; stride <= maxStride; stride += width)
            {
                string label = stride == width
                    ? $"full sequence, {width}-byte values"
                    : $"full sequence, {width}-byte values, stride {stride}";

                anyHit |= Report(data, values, width, stride, label, context, anchors);
            }
        }

        if (anyHit == false)
        {
            Console.WriteLine("The full sequence was not found. Trying the two halves separately,");
            Console.WriteLine("in case the primary and secondary counters live in two distinct tables.");
            Console.WriteLine();

            long[] firstHalf = values[..(values.Length / 2)];
            long[] secondHalf = values[(values.Length / 2)..];

            foreach (int width in widths)
            {
                Report(data, EveryOther(values, 0), width, width, $"odd-indexed values (primaries?), {width}-byte", context);
                Report(data, EveryOther(values, 1), width, width, $"even-indexed values (secondaries?), {width}-byte", context);
                Report(data, firstHalf, width, width, $"first half, {width}-byte", context);
                Report(data, secondHalf, width, width, $"second half, {width}-byte", context);
            }
        }

        return 0;
    }

    /// <summary>
    /// Finds windows of consecutive values holding the same multiset as the expected one, whatever
    /// their order. The weapon order used by the save data has no reason to match the in game one.
    /// </summary>
    private static int ReportUnordered(byte[] data, long[] values, int[] widths, int context)
    {
        Dictionary<long, int> expected = Count(values);

        foreach (int width in widths)
        {
            int span = values.Length * width;
            var hits = new List<int>();

            for (int offset = 0; offset + span <= data.Length; offset += width)
            {
                var window = new long[values.Length];

                for (int i = 0; i < values.Length; i++)
                    window[i] = Read(data, offset + i * width, width);

                if (SameCounts(expected, Count(window)))
                    hits.Add(offset);
            }

            Console.WriteLine($"=== {hits.Count} unordered match(es), {width}-byte values ===");

            foreach (int offset in hits.Take(32))
            {
                Console.WriteLine($"  offset 0x{offset:X6} ({offset})");
                Console.WriteLine("    values: " + string.Join(", ",
                    Enumerable.Range(0, values.Length).Select(i => Read(data, offset + i * width, width))));
                PrintContext(data, offset, span, context);
            }

            if (hits.Count > 32)
                Console.WriteLine($"  ... and {hits.Count - 32} more match(es)");

            Console.WriteLine();
        }

        return 0;
    }

    private static Dictionary<long, int> Count(long[] values)
    {
        var counts = new Dictionary<long, int>();

        foreach (long value in values)
            counts[value] = counts.GetValueOrDefault(value) + 1;

        return counts;
    }

    private static bool SameCounts(Dictionary<long, int> a, Dictionary<long, int> b)
    {
        if (a.Count != b.Count)
            return false;

        foreach ((long value, int count) in a)
        {
            if (b.GetValueOrDefault(value) != count)
                return false;
        }

        return true;
    }

    private static long[] EveryOther(long[] values, int start)
        => [.. values.Where((_, i) => i % 2 == start)];

    private static bool Report(byte[] data, long[] values, int width, int stride, string label, int context, int[]? anchors = null)
    {
        List<int> hits = Search(data, values, width, stride, anchors);

        if (hits.Count == 0)
            return false;

        Console.WriteLine($"=== {hits.Count} match(es) for {label} ===");

        foreach (int offset in hits.Take(32))
        {
            Console.WriteLine($"  offset 0x{offset:X6} ({offset})");
            PrintContext(data, offset, values.Length * stride, context);
        }

        if (hits.Count > 32)
            Console.WriteLine($"  ... and {hits.Count - 32} more match(es)");

        Console.WriteLine();

        return true;
    }

    private static List<int> Search(byte[] data, long[] values, int width, int stride, int[]? anchors = null)
    {
        var hits = new List<int>();

        int span = (values.Length - 1) * stride + width;

        IEnumerable<int> offsets = anchors ?? Enumerable.Range(0, Math.Max(0, data.Length - span + 1));

        foreach (int offset in offsets)
        {
            if (offset + span > data.Length)
                continue;

            bool match = true;

            for (int i = 0; i < values.Length; i++)
            {
                if (Read(data, offset + i * stride, width) != values[i])
                {
                    match = false;
                    break;
                }
            }

            if (match)
                hits.Add(offset);
        }

        return hits;
    }

    private static long Read(byte[] data, int offset, int width) => width switch
    {
        1 => data[offset],
        2 => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2)),
        4 => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset, 4)),
        8 => (long)BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(offset, 8)),
        _ => throw new ArgumentOutOfRangeException(nameof(width), $"Unsupported value width '{width}'.")
    };

    private static void PrintContext(byte[] data, int offset, int length, int context)
    {
        int start = Math.Max(0, offset - context);
        int end = Math.Min(data.Length, offset + length + context);

        Console.Write("    ");

        for (int i = start; i < end; i++)
        {
            if (i == offset)
                Console.Write("[ ");
            else if (i == offset + length)
                Console.Write("] ");

            Console.Write($"{data[i]:X2} ");
        }

        if (offset + length >= end)
            Console.Write("]");

        Console.WriteLine();
    }
}
