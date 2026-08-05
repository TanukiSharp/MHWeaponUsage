using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using MHWildsSaveUtils;

namespace MHWWeaponUsage.ViewModels;

public class SelectorSaveDataSlotViewModel : ViewModelBase
{
    public bool IsSelected
    {
        get;
        set => SetValue(ref field, value);
    }

    public int SlotNumber { get; }
    public string HunterName { get; }
    public string Playtime { get; }
    public int QuestCount { get; }

    public ICommand SelectionCommand { get; }

    public WeaponUsageSaveSlot WeaponUsage { get; }

    private readonly Action onSelection;

    public SelectorSaveDataSlotViewModel(Action onSelection, WeaponUsageSaveSlot saveDataInfo)
    {
        ArgumentNullException.ThrowIfNull(onSelection);
        ArgumentNullException.ThrowIfNull(saveDataInfo);

        this.onSelection = onSelection;

        WeaponUsage = saveDataInfo;

        SlotNumber = saveDataInfo.SlotNumber;
        HunterName = saveDataInfo.HunterName;
        Playtime = saveDataInfo.PlaytimeText;
        QuestCount = saveDataInfo.QuestCount;

        SelectionCommand = new AnonymousCommand(OnSelection);
    }

    private void OnSelection()
    {
        IsSelected = true;
        onSelection();
    }
}

public class SelectorAccountViewModel : ViewModelBase
{
    public string UserId { get; }
    public IReadOnlyCollection<SelectorSaveDataSlotViewModel> SaveDataSlots { get; }

    public SelectorAccountViewModel(Action onSelection, string userId, IEnumerable<WeaponUsageSaveSlot> saveDataSlots)
    {
        UserId = userId;

        SaveDataSlots = saveDataSlots
            .Select(x => new SelectorSaveDataSlotViewModel(onSelection, x))
            .ToList()
            .AsReadOnly();
    }
}

public class SaveSlotSelectorViewModel : ViewModelBase
{
    private readonly ObservableCollection<SelectorAccountViewModel> accounts = [];
    public ReadOnlyObservableCollection<SelectorAccountViewModel> Accounts { get; }

    public event EventHandler? SelectionDone;

    public WeaponUsageSaveSlot? SelectedWeaponUsage => Accounts
        .SelectMany(account => account.SaveDataSlots)
        .FirstOrDefault(saveDataSlot => saveDataSlot.IsSelected)
        ?.WeaponUsage;

    public SaveSlotSelectorViewModel()
    {
        Accounts = new ReadOnlyObservableCollection<SelectorAccountViewModel>(accounts);
    }

    public void ClearSelection()
    {
        foreach (SelectorSaveDataSlotViewModel saveDataSlot in Accounts.SelectMany(account => account.SaveDataSlots))
            saveDataSlot.IsSelected = false;
    }

    public void AddSaveData(string userId, IEnumerable<WeaponUsageSaveSlot> saveDataSlotItems)
        => accounts.Add(new SelectorAccountViewModel(OnSelection, userId, saveDataSlotItems));

    private void OnSelection() => SelectionDone?.Invoke(this, EventArgs.Empty);

    public void Clear() => accounts.Clear();
}
