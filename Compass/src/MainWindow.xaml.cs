using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Windowing;
using Windows.Graphics;
using Compass.Core;
using Compass.ViewModels;
using Compass.Services;

namespace Compass.Views;

public sealed partial class MainWindow : Window
{
    public MainViewModel ViewModel => (MainViewModel)DataContext;
    private AppWindow? _appWindow;
    private OverlappedPresenter? _presenter;

    public MainWindow()
    {
        InitializeComponent();
        InitializeWindow();
        InitializeViewModel();
    }

    private void InitializeWindow()
    {
        // Get the AppWindow for custom title bar and window management
        var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
        _appWindow = AppWindow.GetFromWindowId(windowId);
        _presenter = _appWindow.Presenter as OverlappedPresenter;

        if (_presenter != null)
        {
            _presenter.SetBorderAndTitleBar(true, false);
            _presenter.IsResizable = true;
            _presenter.IsMaximizable = true;
            _presenter.IsMinimizable = true;
        }

        // Set minimum size
        _appWindow?.Resize(new SizeInt32(1024, 768));

        // Center on screen
        CenterWindow();

        // Handle system backdrop changes
        SystemBackdropChanged += OnSystemBackdropChanged;
    }

    private void InitializeViewModel()
    {
        ViewModel.Initialize(this, TabContentHost, Sidebar, UnifiedToolbar);
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SystemBackdrop))
        {
            SystemBackdrop = ViewModel.SystemBackdrop;
        }
        else if (e.PropertyName == nameof(MainViewModel.ToolbarHeight))
        {
            // Toolbar height changed - layout will update via binding
        }
    }

    private void OnSystemBackdropChanged(object sender, object args)
    {
        ViewModel.OnSystemBackdropChanged();
    }

    private void CenterWindow()
    {
        if (_appWindow == null) return;

        var displayArea = DisplayArea.GetFromWindowId(_appWindow.Id, DisplayAreaFallback.Nearest);
        var centerX = (displayArea.WorkArea.Width - 1200) / 2;
        var centerY = (displayArea.WorkArea.Height - 800) / 2;
        _appWindow.Move(new PointInt32(centerX, centerY));
    }

    private void OnSidebarResizeDragDelta(object sender, DragDeltaEventArgs e)
    {
        ViewModel.AdjustSidebarWidth(e.HorizontalChange);
    }

    private void OnSidebarResizeDragCompleted(object sender, DragCompletedEventArgs e)
    {
        ViewModel.CommitSidebarWidth();
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        ViewModel.Shutdown();
    }
}