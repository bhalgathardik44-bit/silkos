using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Windowing;
using WinRT.Interop;
using Compass.ViewModels;
using Compass.Models;

namespace Compass;

public sealed partial class MainWindow : Window
{
    public int Id { get; set; }
    public bool IsPrivate { get; set; }

    private AppWindow? _appWindow;
    private OverlappedPresenter? _presenter;

    public MainWindow()
    {
        InitializeComponent();
        
        // Set up custom title bar
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(DragRegion);
        
        // Get AppWindow for custom window controls
        var hWnd = WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
        _appWindow = AppWindow.GetFromWindowId(windowId);
        _presenter = _appWindow.Presenter as OverlappedPresenter;

        // Set icon
        // AppWindow.TitleBar.Icon = ...

        Loaded += OnLoaded;
        Closed += OnClosed;
        SizeChanged += OnSizeChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.Initialize(this, TabContentHost, Sidebar, Toolbar);
        }

        UpdateMaximizeIcon();
    }

    private void OnClosed(object sender, WindowEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.Shutdown();
        }
    }

    private void OnSizeChanged(object sender, WindowSizeChangedEventArgs e)
    {
        UpdateMaximizeIcon();
    }

    private void UpdateMaximizeIcon()
    {
        if (MaximizeIcon != null)
        {
            MaximizeIcon.Glyph = _presenter?.State == OverlappedPresenterState.Maximized ? "\uE923" : "\uE922";
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
    {
        _presenter?.Minimize();
    }

    private void OnMaximizeClick(object sender, RoutedEventArgs e)
    {
        if (_presenter?.State == OverlappedPresenterState.Maximized)
        {
            _presenter.Restore();
        }
        else
        {
            _presenter?.Maximize();
        }
        UpdateMaximizeIcon();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnLeftResize(object sender, ManipulationDeltaRoutedEventArgs e)
    {
        // Handle left resize
    }

    private void OnRightResize(object sender, ManipulationDeltaRoutedEventArgs e)
    {
        // Handle right resize
    }

    private void OnBottomResize(object sender, ManipulationDeltaRoutedEventArgs e)
    {
        // Handle bottom resize
    }

    // Keyboard shortcuts
    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            var ctrl = (e.KeyModifiers & VirtualKeyModifiers.Control) == VirtualKeyModifiers.Control;
            var shift = (e.KeyModifiers & VirtualKeyModifiers.Shift) == VirtualKeyModifiers.Shift;
            var alt = (e.KeyModifiers & VirtualKeyModifiers.Menu) == VirtualKeyModifiers.Menu;

            // Ctrl+T - New Tab
            if (ctrl && e.Key == VirtualKey.T)
            {
                vm.NewTabCommand.Execute(null);
                e.Handled = true;
            }
            // Ctrl+Shift+T - Reopen Closed Tab
            else if (ctrl && shift && e.Key == VirtualKey.T)
            {
                vm.TabManager.ReopenClosedTab();
                e.Handled = true;
            }
            // Ctrl+W - Close Tab
            else if (ctrl && e.Key == VirtualKey.W)
            {
                if (vm.TabManager.ActiveTab != null)
                {
                    vm.TabManager.CloseTab(vm.TabManager.ActiveTab);
                }
                e.Handled = true;
            }
            // Ctrl+N - New Window
            else if (ctrl && e.Key == VirtualKey.N)
            {
                if (shift)
                {
                    vm.NewPrivateWindowCommand.Execute(null);
                }
                else
                {
                    var browserService = (App.Current as App)?.Services.GetService<IBrowserService>();
                    browserService?.CreateNewWindow();
                }
                e.Handled = true;
            }
            // Ctrl+L / Alt+D / F6 - Focus Address Bar
            else if ((ctrl && e.Key == VirtualKey.L) || (alt && e.Key == VirtualKey.D) || e.Key == VirtualKey.F6)
            {
                Toolbar.FocusAddressBar();
                e.Handled = true;
            }
            // Ctrl+Shift+B - Toggle Sidebar
            else if (ctrl && shift && e.Key == VirtualKey.B)
            {
                vm.ToggleSidebarCommand.Execute(null);
                e.Handled = true;
            }
            // Ctrl+J - Downloads
            else if (ctrl && e.Key == VirtualKey.J)
            {
                vm.TabManager.CreateTab("compass:downloads");
                e.Handled = true;
            }
            // Ctrl+H - History
            else if (ctrl && e.Key == VirtualKey.H)
            {
                vm.TabManager.CreateTab("compass:history");
                e.Handled = true;
            }
            // Ctrl+Shift+Delete - Clear Data
            else if (ctrl && shift && e.Key == VirtualKey.Delete)
            {
                vm.TabManager.CreateTab("compass:settings#clearData");
                e.Handled = true;
            }
            // Ctrl+Shift+\\ - Tab Overview
            else if (ctrl && shift && e.Key == VirtualKey.Backslash)
            {
                vm.ToggleTabOverviewCommand.Execute(null);
                e.Handled = true;
            }
            // F11 - Fullscreen
            else if (e.Key == VirtualKey.F11)
            {
                if (_presenter?.State == OverlappedPresenterState.Maximized)
                {
                    _presenter.Restore();
                }
                else
                {
                    _presenter?.Maximize();
                }
                e.Handled = true;
            }
            // Escape - Stop/Close Popovers
            else if (e.Key == VirtualKey.Escape)
            {
                TabContentHost.HideFindBar();
                vm.TabOverviewViewModel.Close();
                vm.SettingsViewModel.Close();
                e.Handled = true;
            }
        }

        base.OnKeyDown(e);
    }
}

// Converters for MainWindow
namespace Compass.Converters
{
    public class TabStripHeightConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is ToolbarLayout.Separate ? 36.0 : 44.0;
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }
}