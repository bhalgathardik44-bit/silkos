using System.Collections.ObjectModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Compass.Core;
using Compass.Views;

namespace Compass.Services;

public sealed class WindowManager : IWindowManager
{
    private readonly IServiceProvider _services;
    private readonly ILogger<WindowManager> _logger;
    private readonly ObservableCollection<Window> _windows = new();

    public event EventHandler<WindowEventArgs>? WindowCreated;
    public event EventHandler<WindowEventArgs>? WindowClosed;

    public IReadOnlyList<Window> Windows => _windows;

    public WindowManager(IServiceProvider services, ILogger<WindowManager> logger)
    {
        _services = services;
        _logger = logger;
    }

    public Window CreateWindow(string? url = null, bool isPrivate = false)
    {
        var window = _services.GetRequiredService<MainWindow>();
        
        // Initialize the window with the URL
        if (window.DataContext is MainViewModel vm)
        {
            vm.InitializeForUrl(url ?? "compass:start", isPrivate);
        }

        _windows.Add(window);
        WindowCreated?.Invoke(this, new WindowEventArgs { Window = window });

        // Handle window closed
        window.Closed += (sender, args) =>
        {
            _windows.Remove(window);
            WindowClosed?.Invoke(this, new WindowEventArgs { Window = window });
        };

        window.Activate();
        return window;
    }

    public void CloseWindow(Window window)
    {
        window.Close();
    }

    public Window? GetWindowById(int id)
    {
        // WinUI 3 doesn't have a simple window ID, would need to track differently
        return _windows.FirstOrDefault();
    }

    public void BringToFront(Window window)
    {
        window.Activate();
    }
}