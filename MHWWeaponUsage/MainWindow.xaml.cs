using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MHWSaveUtils;
using MHWWeaponUsage.ViewModels;

namespace MHWWeaponUsage;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly RootViewModel rootViewModel;

    public MainWindow()
    {
        InitializeComponent();

        rootViewModel = new RootViewModel(OnBeginMiniMode);
        rootViewModel.MiniModeChanged += RootViewModel_MiniModeChanged;

        DataContext = rootViewModel;

        rootViewModel.Reload().Forget();

        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        PresentationSource? source = PresentationSource.FromVisual(this);

        if (source?.CompositionTarget is null)
            return;

        monitorScaleX = source.CompositionTarget.TransformToDevice.M11;
        monitorScaleY = source.CompositionTarget.TransformToDevice.M22;
    }

    private void RootViewModel_MiniModeChanged(object? sender, EventArgs e) => Topmost = rootViewModel.IsMiniMode;

    private Task<WeaponUsageSaveSlotInfo?> OnBeginMiniMode()
    {
        int saveSlotCount = rootViewModel.Accounts.Sum(x => x.SaveDataItems.Count);

        if (saveSlotCount == 0)
            return Task.FromResult<WeaponUsageSaveSlotInfo?>(null);

        if (saveSlotCount == 1)
        {
            foreach (AccountViewModel account in rootViewModel.Accounts)
            {
                if (account.SaveDataItems.Count == 1)
                    return Task.FromResult<WeaponUsageSaveSlotInfo?>(account.SaveDataItems[0].SaveSlotInfo);
            }
        }

        var selectorWindow = new SaveSlotSelectorWindow(rootViewModel.SelectorViewModel);

        if (selectorWindow.ShowDialog() != true)
            return Task.FromResult<WeaponUsageSaveSlotInfo?>(null);

        return Task.FromResult(rootViewModel.SelectorViewModel.SelectedWeaponUsage);
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);

        if (rootViewModel.IsMiniMode)
            Topmost = true;
    }

    #region Moving window

    private double monitorScaleX = 1.0;
    private double monitorScaleY = 1.0;

    private Point originMousePosition;
    private Point originWindowPosition;

    private static T? FindParentOfType<T>(Visual? current) where T : FrameworkElement
    {
        while (current is not null)
        {
            if (current is T typed)
                return typed;

            current = VisualTreeHelper.GetParent(current) as Visual;
        }

        return null;
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);

        var originalSource = e.OriginalSource as Visual;

        if (FindParentOfType<ComboBox>(originalSource) is not null ||
            FindParentOfType<ComboBoxItem>(originalSource) is not null ||
            FindParentOfType<Button>(originalSource) is not null)
            return;

        originMousePosition = PointToScreen(e.GetPosition(this));
        originWindowPosition = new Point(Left, Top);

        // Very important to capture AFTER acquiring the position
        CaptureMouse();
    }

    protected override void OnPreviewMouseMove(MouseEventArgs e)
    {
        base.OnPreviewMouseMove(e);

        if (IsMouseCaptured == false)
            return;

        Point currentPosition = PointToScreen(e.GetPosition(this));

        Left = originWindowPosition.X + (currentPosition.X - originMousePosition.X) / monitorScaleX;
        Top = originWindowPosition.Y + (currentPosition.Y - originMousePosition.Y) / monitorScaleY;
    }

    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);

        ReleaseMouseCapture();
    }

    #endregion
}
