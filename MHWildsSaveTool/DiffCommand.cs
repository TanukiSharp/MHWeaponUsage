using System.Buffers.Binary;

namespace MHWildsSaveTool;

/// <summary>
/// Compares two raw save data dumps and reports the isolated int32 counters that changed by a
/// given delta. This is the core of the offsets reverse engineering process: dump, play a tiny
/// bit, dump again, and look for the one counter that went up by one.
/// </summary>
internal static class DiffCommand
{
    /// <summary>
    /// Maximum length, in bytes, of a run of changed bytes for it to be a plausible int32 counter.
    /// </summary>
    private const int MaxRunLength = 4;

    public static int Run(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("diff: missing <before.bin> and/or <after.bin> arguments.");
            return 1;
        }

        byte[] before = File.ReadAllBytes(args[0]);
        byte[] after = File.ReadAllBytes(args[1]);

        int delta = int.Parse(Args.GetOption(args, "--delta") ?? "1");
        uint? from = Args.GetOption(args, "--from") is string f ? uint.Parse(f) : null;
        int context = int.Parse(Args.GetOption(args, "--context") ?? "32");
        string? find = Args.GetOption(args, "--find");

        Console.WriteLine($"before: {args[0]} ({before.Length:N0} bytes)");
        Console.WriteLine($"after : {args[1]} ({after.Length:N0} bytes)");

        if (before.Length != after.Length)
        {
            Console.WriteLine(
                $"warning: the two dumps have different sizes ({after.Length - before.Length:+#;-#;0} bytes), " +
                "comparing the common prefix only. Offsets past the first insertion are meaningless.");
        }

        int length = Math.Min(before.Length, after.Length);

        bool[] changed = new bool[length];
        int changedCount = 0;

        for (int i = 0; i < length; i++)
        {
            if (before[i] != after[i])
            {
                changed[i] = true;
                changedCount++;
            }
        }

        List<(int Start, int Length)> runs = GetChangedRuns(changed);

        Console.WriteLine($"changed: {changedCount:N0} bytes in {runs.Count:N0} run(s)");
        Console.WriteLine();

        if (changedCount == 0)
        {
            Console.WriteLine("The two dumps are identical, nothing to report.");
            return 0;
        }

        List<Candidate> candidates = FindCandidates(before, after, runs, delta);

        if (from != null)
        {
            candidates = [.. candidates.Where(c => c.Before == from.Value)];
            Console.WriteLine($"(filtered on a 'before' value of {from.Value})");
        }

        Console.WriteLine($"=== {candidates.Count} isolated int32 candidate(s) with delta {delta:+#;-#;0}, most isolated first ===");
        Console.WriteLine();

        foreach (Candidate candidate in candidates)
        {
            Console.WriteLine(
                $"offset 0x{candidate.Offset:X6} ({candidate.Offset}) : " +
                $"{candidate.Before} -> {candidate.After}   " +
                $"[isolation: {candidate.Isolation} unchanged bytes around]");

            PrintContext(before, after, candidate.Offset, context);
            Console.WriteLine();
        }

        if (candidates.Count == 0)
        {
            Console.WriteLine("No isolated candidate found. The changed runs are listed below, ");
            Console.WriteLine("try a wider --delta or look for a different value size.");
            Console.WriteLine();

            foreach ((int start, int runLength) in runs.Take(64))
                Console.WriteLine($"  run at 0x{start:X6} ({start}), {runLength} byte(s)");

            if (runs.Count > 64)
                Console.WriteLine($"  ... and {runs.Count - 64} more run(s)");
        }

        if (find != null)
            PrintSearch(after, find);

        return 0;
    }

    private static List<(int Start, int Length)> GetChangedRuns(bool[] changed)
    {
        var runs = new List<(int, int)>();
        int i = 0;

        while (i < changed.Length)
        {
            if (changed[i] == false)
            {
                i++;
                continue;
            }

            int start = i;

            while (i < changed.Length && changed[i])
                i++;

            runs.Add((start, i - start));
        }

        return runs;
    }

    private readonly record struct Candidate(int Offset, uint Before, uint After, int Isolation);

    /// <summary>
    /// A candidate is a run of at most 4 changed bytes whose enclosing int32 changed by exactly
    /// the expected delta. Candidates are ranked by how far away the closest other change is.
    /// </summary>
    private static List<Candidate> FindCandidates(byte[] before, byte[] after, List<(int Start, int Length)> runs, int delta)
    {
        var candidates = new List<Candidate>();

        for (int r = 0; r < runs.Count; r++)
        {
            (int start, int runLength) = runs[r];

            if (runLength > MaxRunLength)
                continue;

            // The int32 holding the run can start anywhere from 3 bytes before it up to its own start.
            for (int offset = Math.Max(0, start + runLength - 4); offset <= start; offset++)
            {
                if (offset + 4 > before.Length || offset + 4 > after.Length)
                    continue;

                uint beforeValue = BinaryPrimitives.ReadUInt32LittleEndian(before.AsSpan(offset, 4));
                uint afterValue = BinaryPrimitives.ReadUInt32LittleEndian(after.AsSpan(offset, 4));

                if (afterValue - beforeValue != unchecked((uint)delta))
                    continue;

                int isolation = Math.Min(
                    r > 0 ? start - (runs[r - 1].Start + runs[r - 1].Length) : int.MaxValue,
                    r < runs.Count - 1 ? runs[r + 1].Start - (start + runLength) : int.MaxValue);

                candidates.Add(new Candidate(offset, beforeValue, afterValue, isolation));
                break;
            }
        }

        return [.. candidates.OrderByDescending(c => c.Isolation).ThenBy(c => c.Offset)];
    }

    private static void PrintContext(byte[] before, byte[] after, int offset, int context)
    {
        int start = Math.Max(0, offset - context);
        int end = Math.Min(Math.Min(before.Length, after.Length), offset + 4 + context);

        Console.WriteLine("  before: " + FormatHex(before, start, end, offset));
        Console.WriteLine("  after : " + FormatHex(after, start, end, offset));
        Console.WriteLine("  neighbouring int32 (after, aligned on the candidate):");

        for (int neighbour = offset - 16; neighbour <= offset + 16; neighbour += 4)
        {
            if (neighbour < 0 || neighbour + 4 > after.Length)
                continue;

            uint value = BinaryPrimitives.ReadUInt32LittleEndian(after.AsSpan(neighbour, 4));
            string marker = neighbour == offset ? " <--" : string.Empty;

            Console.WriteLine($"    {neighbour - offset,+4:+#;-#;0} : 0x{neighbour:X6} = {value}{marker}");
        }
    }

    /// <summary>
    /// Renders a byte range as hexadecimal, wrapping the bytes of the candidate int32 in brackets.
    /// </summary>
    private static string FormatHex(byte[] data, int start, int end, int highlightOffset)
    {
        var text = new System.Text.StringBuilder();

        for (int i = start; i < end; i++)
        {
            if (i == highlightOffset)
                text.Append('[');
            else if (i == highlightOffset + 4)
                text.Append(']');
            else if (i > start)
                text.Append(' ');

            text.Append(data[i].ToString("X2"));
        }

        if (highlightOffset + 4 >= end)
            text.Append(']');

        return text.ToString();
    }

    /// <summary>
    /// Reports every offset at which the given value appears in the dump, as an int32 and as an
    /// int16. Handy to confirm a candidate by looking for known values around it.
    /// </summary>
    private static void PrintSearch(byte[] data, string find)
    {
        if (uint.TryParse(find, out uint value) == false)
        {
            Console.WriteLine($"--find: '{find}' is not a valid unsigned integer, ignored.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine($"=== occurrences of {value} in the 'after' dump ===");

        int count = 0;

        for (int i = 0; i + 4 <= data.Length; i++)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(i, 4)) == value)
            {
                Console.WriteLine($"  int32 at 0x{i:X6} ({i})");
                count++;
            }

            if (count >= 256)
            {
                Console.WriteLine("  ... too many occurrences, stopping here.");
                break;
            }
        }

        if (count == 0)
            Console.WriteLine("  none.");
    }
}
