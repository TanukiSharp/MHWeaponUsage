using System;
using System.Windows;
using MHWWeaponUsage.ViewModels;

namespace MHWWeaponUsage;

/// <summary>
/// Interaction logic for SaveSlotSelectorWindow.xaml
/// </summary>
public partial class SaveSlotSelectorWindow : Window
{
    private readonly SaveSlotSelectorViewModel saveSlotSelectorViewModel;

    public SaveSlotSelectorWindow(SaveSlotSelectorViewModel saveSlotSelectorViewModel)
    {
        ArgumentNullException.ThrowIfNull(saveSlotSelectorViewModel);

        InitializeComponent();

        this.saveSlotSelectorViewModel = saveSlotSelectorViewModel;

        saveSlotSelectorViewModel.ClearSelection();
        saveSlotSelectorViewModel.SelectionDone += SaveSlotSelectorViewModel_SelectionDone;

        DataContext = saveSlotSelectorViewModel;
    }

    private void SaveSlotSelectorViewModel_SelectionDone(object? sender, EventArgs e) => DialogResult = true;

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);

        saveSlotSelectorViewModel.SelectionDone -= SaveSlotSelectorViewModel_SelectionDone;
    }
}
