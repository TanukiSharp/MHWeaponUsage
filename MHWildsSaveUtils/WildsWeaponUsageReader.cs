using System.Buffers.Binary;

namespace MHWildsSaveUtils;

/// <summary>
/// Weapon usage counters of a single quest category, as stored in a
/// app.savedata.cProfileClearNumPerCategoryParam record.
/// </summary>
/// <param name="CategoryFixedId">Identifier of the quest category.</param>
/// <param name="QuestCount">Number of quests cleared in this category. Equals the sum of <paramref name="MainWeaponUseCount"/>.</param>
/// <param name="MainWeaponUseCount">Times each weapon was used as the main weapon, indexed by <see cref="WeaponType"/>.</param>
/// <param name="SubWeaponUseCount">Times each weapon was used as the secondary weapon, indexed by <see cref="WeaponType"/>.</param>
/// <param name="Offset">Offset of the record in the decrypted save data, for diagnostics.</param>
public sealed record WeaponUsageCategory(
    uint CategoryFixedId,
    int QuestCount,
    IReadOnlyList<int> MainWeaponUseCount,
    IReadOnlyList<int> SubWeaponUseCount,
    int Offset)
{
    /// <summary>
    /// The category this record stands for.
    /// </summary>
    public QuestCategory Category { get; } = QuestCategoryExtensions.FromId(CategoryFixedId);

    /// <summary>
    /// Whether this category is one of the arena ones, which the game leaves out of its default
    /// 'All Non-Arena Quests' totals.
    /// </summary>
    public bool IsArena => Category.IsArena();
}

/// <summary>
/// Weapon usage of a single save slot, which is to say of a single hunter.
/// </summary>
/// <param name="SlotNumber">One based index of the slot in the save data file.</param>
/// <param name="Offset">Offset the slot starts at in the decrypted save data.</param>
/// <param name="HunterName">Name of the hunter. Unplayed slots carry the default 'HUNTER'.</param>
/// <param name="Playtime">Time played on this slot. Zero on an unplayed slot.</param>
/// <param name="Categories">The quest categories the slot holds counters for.</param>
public sealed record WeaponUsageSaveSlot(
    int SlotNumber,
    int Offset,
    string HunterName,
    TimeSpan Playtime,
    IReadOnlyList<WeaponUsageCategory> Categories)
{
    /// <summary>
    /// Whether the slot holds an actual hunter. The game keeps three slots in the file at all
    /// times, the unplayed ones being zeroed out.
    /// </summary>
    public bool IsUsed => Playtime > TimeSpan.Zero;

    /// <summary>
    /// Playtime the way the game itself displays it: hours are not wrapped into days.
    /// </summary>
    public string PlaytimeText => $"{(int)Playtime.TotalHours}:{Playtime.Minutes:00}:{Playtime.Seconds:00}";

    /// <summary>Total number of quests cleared, arena included.</summary>
    public int QuestCount => Categories.Sum(x => x.QuestCount);

    /// <summary>
    /// The save data file this slot was read from. Set by the caller, as the reader works on a
    /// buffer and knows nothing about where it came from.
    /// </summary>
    public WildsSaveDataInfo SaveDataInfo { get; set; }

    /// <summary>
    /// Counters of the given category, or zeroes when the slot has no record for it.
    /// </summary>
    public WeaponUsageCategory? GetCategory(QuestCategory category)
        => Categories.FirstOrDefault(x => x.Category == category);
}

/// <summary>
/// Reads the per quest category weapon usage counters out of a decrypted Monster Hunter Wilds
/// save data payload.
/// </summary>
/// <remarks>
/// The save data is self describing: every array is preceded by a 24 bytes header holding the
/// hash of the field name, a -1 filler, the element type, the element size, the element count and
/// a trailing zero. Records are located by matching that header rather than by absolute offsets,
/// which move around as the save grows.
/// </remarks>
public static class WildsWeaponUsageReader
{
    /// <summary>Hash of the 'MainWeaponUseNum' field name, which anchors a category record.</summary>
    private const uint MainWeaponUseNumHash = 0xFF07ABD8;

    /// <summary>Hash of the 'SubWeaponUseNum' field name.</summary>
    private const uint SubWeaponUseNumHash = 0xF2B41A64;

    /// <summary>
    /// Hash of the hunter name field. There is exactly one per save slot, and it is the first
    /// field of the slot, which is what makes it usable as a slot boundary.
    /// </summary>
    private const uint HunterNameHash = 0xEE0D7BD9;

    /// <summary>Hash of the playtime field, an int32 count of seconds.</summary>
    private const uint PlaytimeHash = 0x984F9A59;

    /// <summary>Field type of a UTF-16 string.</summary>
    private const uint StringFieldType = 15;

    /// <summary>Field type the playtime is written with.</summary>
    private const uint PlaytimeFieldType = 8;

    /// <summary>Longest hunter name we are willing to read, as a sanity bound.</summary>
    private const uint MaxNameLength = 64;

    private const int ScalarHeaderSize = 12;

    /// <summary>Element type of an int32 array, as written in the array headers.</summary>
    private const uint Int32ElementType = 7;

    /// <summary>
    /// Number of slots the weapon arrays are sized for. The game only has 14 weapons, so the last
    /// two slots are always zero.
    /// </summary>
    private const uint WeaponSlotCount = 16;

    private const int ArrayHeaderSize = 24;

    /// <summary>
    /// Finds every quest category record holding weapon usage counters.
    /// </summary>
    /// <param name="saveData">A decrypted, decompressed save data payload.</param>
    public static IReadOnlyList<WeaponUsageCategory> Read(ReadOnlySpan<byte> saveData)
    {
        var categories = new List<WeaponUsageCategory>();

        // A record spans from its CategoryFixedId up to the end of the secondary weapon array.
        int recordSize = ArrayHeaderSize + 4 * (int)WeaponSlotCount + ArrayHeaderSize + 4 * (int)WeaponSlotCount;

        for (int offset = 20; offset + recordSize <= saveData.Length; offset += 4)
        {
            if (IsArrayHeader(saveData, offset, MainWeaponUseNumHash) == false)
                continue;

            int subHeaderOffset = offset + ArrayHeaderSize + 4 * (int)WeaponSlotCount;

            if (IsArrayHeader(saveData, subHeaderOffset, SubWeaponUseNumHash) == false)
                continue;

            int[] main = ReadWeaponArray(saveData, offset + ArrayHeaderSize);
            int[] sub = ReadWeaponArray(saveData, subHeaderOffset + ArrayHeaderSize);

            int questCount = BinaryPrimitives.ReadInt32LittleEndian(saveData.Slice(offset - 4, 4));

            // The record carries its own checksum of sorts: the quest count of a category is the
            // sum of the times each weapon was used as the main one. Anything else is a record we
            // mis-detected, or one the game has not written yet.
            if (questCount <= 0 || questCount != main.Sum())
                continue;

            uint categoryId = BinaryPrimitives.ReadUInt32LittleEndian(saveData.Slice(offset - 20, 4));

            categories.Add(new WeaponUsageCategory(categoryId, questCount, main, sub, offset));
        }

        return categories;
    }

    /// <summary>
    /// Reads every save slot the file holds, used or not.
    /// </summary>
    /// <remarks>
    /// A save data file always holds three slots, laid out one after the other. Each of them opens
    /// with the hunter name, which is what delimits them, and then holds its quest category records
    /// and its playtime.
    /// </remarks>
    /// <param name="saveData">A decrypted, decompressed save data payload.</param>
    public static IReadOnlyList<WeaponUsageSaveSlot> ReadSaveSlots(ReadOnlySpan<byte> saveData)
    {
        IReadOnlyList<WeaponUsageCategory> categories = Read(saveData);
        IReadOnlyList<(int Offset, string Name)> names = ReadHunterNames(saveData);

        var slots = new List<WeaponUsageSaveSlot>();

        for (int i = 0; i < names.Count; i++)
        {
            int start = names[i].Offset;
            int end = i + 1 < names.Count ? names[i + 1].Offset : saveData.Length;

            TimeSpan playtime = ReadPlaytime(saveData, start, end);

            IReadOnlyList<WeaponUsageCategory> slotCategories =
                [.. categories.Where(x => x.Offset >= start && x.Offset < end)];

            slots.Add(new WeaponUsageSaveSlot(i + 1, start, names[i].Name, playtime, slotCategories));
        }

        return slots;
    }

    /// <summary>
    /// Reads every used save slot, skipping the ones the player never started.
    /// </summary>
    /// <param name="saveData">A decrypted, decompressed save data payload.</param>
    public static IReadOnlyList<WeaponUsageSaveSlot> ReadUsedSaveSlots(ReadOnlySpan<byte> saveData)
        => [.. ReadSaveSlots(saveData).Where(x => x.IsUsed)];

    /// <summary>
    /// Finds the hunter name of each slot, in the order they appear in the file.
    /// </summary>
    private static IReadOnlyList<(int Offset, string Name)> ReadHunterNames(ReadOnlySpan<byte> saveData)
    {
        var names = new List<(int, string)>();

        for (int offset = 0; offset + ScalarHeaderSize <= saveData.Length; offset += 4)
        {
            if (ReadUInt32(saveData, offset) != HunterNameHash)
                continue;

            if (ReadUInt32(saveData, offset + 4) != StringFieldType)
                continue;

            uint length = ReadUInt32(saveData, offset + 8);

            if (length > MaxNameLength || offset + ScalarHeaderSize + 2 * length > saveData.Length)
                continue;

            string name = System.Text.Encoding.Unicode.GetString(
                saveData.Slice(offset + ScalarHeaderSize, 2 * (int)length));

            names.Add((offset, name));
        }

        return names;
    }

    /// <summary>
    /// Reads the playtime field of a slot, which is an int32 count of seconds.
    /// </summary>
    private static TimeSpan ReadPlaytime(ReadOnlySpan<byte> saveData, int start, int end)
    {
        for (int offset = start; offset + ScalarHeaderSize + 4 <= end; offset += 4)
        {
            if (ReadUInt32(saveData, offset) != PlaytimeHash)
                continue;

            if (ReadUInt32(saveData, offset + 4) != PlaytimeFieldType || ReadUInt32(saveData, offset + 8) != 4)
                continue;

            return TimeSpan.FromSeconds(ReadUInt32(saveData, offset + ScalarHeaderSize));
        }

        return TimeSpan.Zero;
    }

    /// <summary>
    /// Sums the per category counters into the totals the hunter profile displays.
    /// </summary>
    /// <param name="categories">The categories to aggregate.</param>
    /// <param name="includeArena">
    /// Whether to include the arena categories. The game defaults to excluding them, which is its
    /// 'All Non-Arena Quests' view; including them gives its 'All Quests' view.
    /// </param>
    public static (int[] Main, int[] Sub) GetTotals(IEnumerable<WeaponUsageCategory> categories, bool includeArena)
    {
        int[] main = new int[WeaponTypeExtensions.Count];
        int[] sub = new int[WeaponTypeExtensions.Count];

        foreach (WeaponUsageCategory category in categories)
        {
            if (category.IsArena && includeArena == false)
                continue;

            for (int i = 0; i < WeaponTypeExtensions.Count; i++)
            {
                main[i] += category.MainWeaponUseCount[i];
                sub[i] += category.SubWeaponUseCount[i];
            }
        }

        return (main, sub);
    }

    /// <summary>
    /// Checks whether the given offset holds the array header of the expected field.
    /// </summary>
    private static bool IsArrayHeader(ReadOnlySpan<byte> saveData, int offset, uint fieldNameHash)
    {
        return ReadUInt32(saveData, offset) == fieldNameHash
            && ReadUInt32(saveData, offset + 4) == 0xFFFFFFFF
            && ReadUInt32(saveData, offset + 8) == Int32ElementType
            && ReadUInt32(saveData, offset + 12) == sizeof(int)
            && ReadUInt32(saveData, offset + 16) == WeaponSlotCount
            && ReadUInt32(saveData, offset + 20) == 0;
    }

    /// <summary>
    /// Reads the counters of the 14 actual weapons, ignoring the unused trailing slots.
    /// </summary>
    private static int[] ReadWeaponArray(ReadOnlySpan<byte> saveData, int offset)
    {
        int[] values = new int[WeaponTypeExtensions.Count];

        for (int i = 0; i < values.Length; i++)
            values[i] = BinaryPrimitives.ReadInt32LittleEndian(saveData.Slice(offset + 4 * i, 4));

        return values;
    }

    private static uint ReadUInt32(ReadOnlySpan<byte> saveData, int offset)
        => BinaryPrimitives.ReadUInt32LittleEndian(saveData.Slice(offset, 4));
}
