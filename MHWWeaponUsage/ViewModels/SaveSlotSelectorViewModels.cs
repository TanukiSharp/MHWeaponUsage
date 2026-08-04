using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using MHWSaveUtils;

namespace MHWWeaponUsage.ViewModels;

public class SelectorSaveDataSlotViewModel : ViewModelBase
{
    public bool IsSelected
    {
        get;
        set => SetValue(ref field, value);
    }

    public int SlotNumber { get; }
    public string Name { get; }
    public uint HR { get; }
    public uint MR { get; }
    public string Playtime { get; }
    public uint Zeni { get; }

    public ICommand SelectionCommand { get; }

    public WeaponUsageSaveSlotInfo WeaponUsage { get; }

    private readonly Action onSelection;

    public SelectorSaveDataSlotViewModel(Action onSelection, WeaponUsageSaveSlotInfo saveDataInfo)
    {
        ArgumentNullException.ThrowIfNull(onSelection);
        ArgumentNullException.ThrowIfNull(saveDataInfo);

        this.onSelection = onSelection;

        WeaponUsage = saveDataInfo;

        SlotNumber = saveDataInfo.SlotNumber;
        Name = saveDataInfo.Name;
        HR = saveDataInfo.HR;
        MR = saveDataInfo.MR;
        Playtime = MiscUtils.PlaytimeToGameString(saveDataInfo.Playtime);
        Zeni = saveDataInfo.Zeni;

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

    public SelectorAccountViewModel(Action onSelection, string userId, IEnumerable<WeaponUsageSaveSlotInfo> saveDataSlots)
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

    public WeaponUsageSaveSlotInfo? SelectedWeaponUsage => Accounts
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

    public void AddSaveData(string userId, IEnumerable<WeaponUsageSaveSlotInfo> saveDataSlotItems)
        => accounts.Add(new SelectorAccountViewModel(OnSelection, userId, saveDataSlotItems));

    private void OnSelection() => SelectionDone?.Invoke(this, EventArgs.Empty);

    public void Clear() => accounts.Clear();
}
