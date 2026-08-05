using System;
using System.Collections.Generic;
using System.Linq;
using MHWildsSaveUtils;

namespace MHWWeaponUsage.ViewModels;

public sealed class SaveDataSlotViewModel : ViewModelBase, IDisposable
{
    public int SlotNumber { get; }
    public string HunterName { get; }
    public string Playtime { get; }
    public int QuestCount { get; }

    public bool IsVisible
    {
        get;
        set => SetValue(ref field, value);
    } = true;

    /// <summary>
    /// One entry per view of the selector, aggregates included. Only the selected one is visible.
    /// </summary>
    public IReadOnlyList<WeaponUsageViewModel> Views { get; }

    public WeaponUsageSaveSlot SaveSlotInfo { get; }

    public SaveDataSlotViewModel(RootViewModel rootViewModel, WeaponUsageSaveSlot saveSlotInfo)
    {
        ArgumentNullException.ThrowIfNull(rootViewModel);
        ArgumentNullException.ThrowIfNull(saveSlotInfo);

        SaveSlotInfo = saveSlotInfo;

        SlotNumber = saveSlotInfo.SlotNumber;
        HunterName = saveSlotInfo.HunterName;
        Playtime = saveSlotInfo.PlaytimeText;
        QuestCount = saveSlotInfo.QuestCount;

        Views = [.. ViewTypeExtensions.All.Select(viewType => Build(rootViewModel, saveSlotInfo, viewType))];
    }

    private static WeaponUsageViewModel Build(RootViewModel rootViewModel, WeaponUsageSaveSlot slot, ViewType viewType)
    {
        QuestCategory? category = viewType.ToQuestCategory();

        if (category is null)
        {
            // One of the two aggregates.
            (int[] main, int[] sub) = WildsWeaponUsageReader.GetTotals(
                slot.Categories,
                includeArena: viewType == ViewType.AllQuests);

            return new WeaponUsageViewModel(rootViewModel, viewType, main, sub);
        }

        WeaponUsageCategory? counters = slot.GetCategory(category.Value);

        // A category the hunter never played has no record in the save data, so it shows as zeroes
        // rather than disappearing from the selector.
        return new WeaponUsageViewModel(
            rootViewModel,
            viewType,
            counters?.MainWeaponUseCount ?? new int[WeaponTypeExtensions.Count],
            counters?.SubWeaponUseCount ?? new int[WeaponTypeExtensions.Count]);
    }

    public void Dispose()
    {
        foreach (WeaponUsageViewModel view in Views)
            view.Dispose();
    }
}
