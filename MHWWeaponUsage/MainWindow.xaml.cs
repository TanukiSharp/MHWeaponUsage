using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using MHWildsSaveUtils;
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

    private void RootViewModel_MiniModeChanged(object? sender, EventArgs e)
    {
        Topmost = rootViewModel.IsMiniMode;

        KeepMiniModeOnScreen();
    }

    protected override void OnLocationChanged(EventArgs e)
    {
        base.OnLocationChanged(e);

        KeepMiniModeOnScreen();
    }

    /// <summary>
    /// Keeps the mini mode overlay from going above the top of the screen it sits on, where its
    /// title-less window would be impossible to grab and drag back down.
    /// </summary>
    private void KeepMiniModeOnScreen()
    {
        if (rootViewModel.IsMiniMode == false || double.IsNaN(Top))
            return;

        // The monitor edge comes back in physical pixels, whereas Top is in device independent
        // ones, so it has to go through the scale of the screen the window is currently on. On a
        // monitor placed above the primary one, this is legitimately negative.
        if (MonitorInterop.GetMonitorTop(new WindowInteropHelper(this).Handle) is not int monitorTop)
            return;

        double minimumTop = monitorTop / GetMonitorScaleY();

        // Assigning Top raises LocationChanged again, but only once: the clamped value is not
        // below the limit any more.
        if (Top < minimumTop)
            Top = minimumTop;
    }

    private double GetMonitorScaleY()
    {
        PresentationSource? source = PresentationSource.FromVisual(this);

        return source?.CompositionTarget?.TransformToDevice.M22 ?? monitorScaleY;
    }

    private Task<WeaponUsageSaveSlot?> OnBeginMiniMode()
    {
        int saveSlotCount = rootViewModel.Accounts.Sum(x => x.SaveDataItems.Count);

        if (saveSlotCount == 0)
            return Task.FromResult<WeaponUsageSaveSlot?>(null);

        if (saveSlotCount == 1)
        {
            foreach (AccountViewModel account in rootViewModel.Accounts)
            {
                if (account.SaveDataItems.Count == 1)
                    return Task.FromResult<WeaponUsageSaveSlot?>(account.SaveDataItems[0].SaveSlotInfo);
            }
        }

        var selectorWindow = new SaveSlotSelectorWindow(rootViewModel.SelectorViewModel);

        if (selectorWindow.ShowDialog() != true)
            return Task.FromResult<WeaponUsageSaveSlot?>(null);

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
