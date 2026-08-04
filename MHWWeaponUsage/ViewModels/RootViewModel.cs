using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using MHWSaveUtils;

namespace MHWWeaponUsage.ViewModels;

public enum Sorting
{
    Tree,
    UsageAscending,
    UsageDescending
}

public enum ViewType
{
    All,
    LowRank,
    HighRank,
    MasterRank,
    Investigations,
    GuidingLands
}

public class RootViewModel : ViewModelBase
{
    private readonly ObservableCollection<AccountViewModel> accounts = [];
    public ReadOnlyObservableCollection<AccountViewModel> Accounts { get; }

    public event EventHandler? MiniModeChanged;
    public event EventHandler? SortingChanged;
    public event EventHandler? ViewTypeChanged;

    public bool IsMiniMode
    {
        get;
        set
        {
            if (SetValue(ref field, value))
                MiniModeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ICommand CloseCommand { get; }
    public ICommand MiniModeToggleCommand { get; }

    public int SortingIndex
    {
        get => (int)Sorting;
        set => Sorting = (Sorting)value;
    }

    public Sorting Sorting
    {
        get;
        set
        {
            if (SetValue(ref field, value))
                SortingChanged?.Invoke(this, EventArgs.Empty);
        }
    } = Sorting.UsageAscending;

    public int ViewTypeIndex
    {
        get => (int)ViewType;
        set => ViewType = (ViewType)value;
    }

    public ViewType ViewType
    {
        get;
        set
        {
            if (SetValue(ref field, value))
                ViewTypeChanged?.Invoke(this, EventArgs.Empty);
        }
    } = ViewType.All;

    public SaveSlotSelectorViewModel SelectorViewModel { get; } = new SaveSlotSelectorViewModel();

    private readonly Func<Task<WeaponUsageSaveSlotInfo?>> onBeginMiniMode;

    private WeaponUsageSaveSlotInfo? miniModeSelection;

    public RootViewModel(Func<Task<WeaponUsageSaveSlotInfo?>> onBeginMiniMode)
    {
        ArgumentNullException.ThrowIfNull(onBeginMiniMode);

        this.onBeginMiniMode = onBeginMiniMode;

        Accounts = new ReadOnlyObservableCollection<AccountViewModel>(accounts);

        MiniModeToggleCommand = new AnonymousCommand(OnMiniMode);
        CloseCommand = new AnonymousCommand(() => Application.Current.Shutdown());
    }

    private async void OnMiniMode()
    {
        var command = (AnonymousCommand)MiniModeToggleCommand;

        command.IsEnabled = false;

        try
        {
            if (IsMiniMode == false)
                await TurnMiniModeOn();
            else
                TurnMiniModeOff();
        }
        finally
        {
            command.IsEnabled = true;
        }
    }

    private async Task TurnMiniModeOn()
    {
        miniModeSelection = await onBeginMiniMode();

        if (miniModeSelection is null)
            return;

        ApplyMiniModeVisibility();

        IsMiniMode = true;
    }

    private void TurnMiniModeOff()
    {
        miniModeSelection = null;

        foreach (AccountViewModel account in Accounts)
        {
            foreach (SaveDataSlotViewModel saveDataItem in account.SaveDataItems)
                saveDataItem.IsVisible = true;

            account.IsVisible = true;
        }

        IsMiniMode = false;
    }

    public void ApplyMiniModeVisibility()
    {
        if (miniModeSelection is null)
            return;

        foreach (AccountViewModel account in Accounts)
        {
            if (account.UserId != miniModeSelection.SaveDataInfo.UserId)
            {
                account.IsVisible = false;
                continue;
            }

            account.IsVisible = true;

            foreach (SaveDataSlotViewModel saveDataItem in account.SaveDataItems)
                saveDataItem.IsVisible = saveDataItem.SlotNumber == miniModeSelection.SlotNumber;
        }
    }

    public async Task Reload()
    {
        foreach (AccountViewModel account in accounts)
            account.Dispose();

        accounts.Clear();

        var taskList = new List<Task>();

        foreach (SaveDataInfo saveDataInfo in FileSystemUtils.EnumerateSaveDataInfo())
        {
            var accountViewModel = new AccountViewModel(this, saveDataInfo);
            accounts.Add(accountViewModel);
            taskList.Add(accountViewModel.InitializeAsync());
        }

        await Task.WhenAll(taskList);

        SelectorViewModel.Clear();

        foreach (AccountViewModel account in accounts)
            SelectorViewModel.AddSaveData(account.UserId, account.SaveDataItems.Select(x => x.SaveSlotInfo));

        if (IsMiniMode)
            ApplyMiniModeVisibility();
    }
}
