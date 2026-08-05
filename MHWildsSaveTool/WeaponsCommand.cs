using MHWildsSaveUtils;

namespace MHWildsSaveTool;

/// <summary>
/// Prints the weapon usage counters of a save data file, per quest category and as totals.
/// </summary>
internal static class WeaponsCommand
{
    private static readonly string[] DisplayNames =
    [
        "Great Sword", "Long Sword", "Sword & Shield", "Dual Blades", "Hammer", "Hunting Horn",
        "Lance", "Gunlance", "Switch Axe", "Charge Blade", "Insect Glaive", "Bow",
        "Light Bowgun", "Heavy Bowgun",
    ];

    public static int Run(string[] args)
    {
        byte[] saveData;

        if (args.Length > 0 && File.Exists(args[0]) && args[0].EndsWith(".bin", StringComparison.OrdinalIgnoreCase)
            && Args.GetOption(args, "--dump") == null)
        {
            // Either an already decrypted dump, or an encrypted save data file.
            byte[] content = File.ReadAllBytes(args[0]);

            saveData = WildsSaveLocator.GetSteamId64FromPath(args[0]) is ulong steamId
                ? WildsSaveFile.Decrypt(content, steamId)
                : content;
        }
        else
        {
            WildsSaveDataInfo? found = WildsSaveLocator.EnumerateSaveDataInfo().Cast<WildsSaveDataInfo?>().FirstOrDefault();

            if (found == null)
            {
                Console.Error.WriteLine("weapons: no save data file found, please provide a file path.");
                return 1;
            }

            Console.WriteLine($"Save: {found.Value.SaveDataFullFilename}");
            saveData = WildsSaveFile.Decrypt(found.Value.SaveDataFullFilename, found.Value.SteamId64);
        }

        IReadOnlyList<WeaponUsageSaveSlot> slots = WildsWeaponUsageReader.ReadUsedSaveSlots(saveData);

        Console.WriteLine($"{slots.Count} save slot(s) found.");

        for (int s = 0; s < slots.Count; s++)
        {
            WeaponUsageSaveSlot slot = slots[s];

            Console.WriteLine();
            Console.WriteLine(
                $"=== slot {slot.SlotNumber} @ 0x{slot.Offset:X6} : {slot.HunterName}, " +
                $"playtime {slot.PlaytimeText}, {slot.QuestCount} quest(s) ===");

            foreach (WeaponUsageCategory category in slot.Categories)
            {
                Console.WriteLine(
                    $"  category 0x{category.CategoryFixedId:X8} : " +
                    $"{category.QuestCount} quest(s){(category.IsArena ? " [arena]" : string.Empty)}");
            }

            (int[] nonArenaMain, int[] nonArenaSub) = WildsWeaponUsageReader.GetTotals(slot.Categories, includeArena: false);
            (int[] allMain, int[] allSub) = WildsWeaponUsageReader.GetTotals(slot.Categories, includeArena: true);

            Console.WriteLine();
            Console.WriteLine($"  {"",-16}{"Non-Arena",-14}{"All Quests",-14}");

            for (int d = 0; d < WeaponTypeExtensions.DisplayOrder.Length; d++)
            {
                int i = (int)WeaponTypeExtensions.DisplayOrder[d];

                Console.WriteLine(
                    $"  {DisplayNames[d],-16}" +
                    $"{$"{nonArenaMain[i]} {nonArenaSub[i]}",-14}" +
                    $"{$"{allMain[i]} {allSub[i]}",-14}");
            }

            Console.WriteLine();
            Console.WriteLine($"  {"TOTAL",-16}{$"{nonArenaMain.Sum()} {nonArenaSub.Sum()}",-14}{$"{allMain.Sum()} {allSub.Sum()}",-14}");
        }

        return 0;
    }
}
