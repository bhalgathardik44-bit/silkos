using System.Collections.ObjectModel;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Compass.Core;
using Compass.Models;
using Compass.Views;

namespace Compass.Services;

public sealed class WindowManager : IWindowManager
{
    private readonly ILogger<WindowManager> _logger;
    private readonly ObservableCollection<Window> _windows = new();
    private int _nextWindowId = 1;

    public event EventHandler<WindowEventArgs>? WindowCreated;
    public event EventHandler<WindowEventArgs>? WindowClosed;

    public IReadOnlyList<Window> Windows => _windows;

    public WindowManager(ILogger<WindowManager> logger)
    {
        _logger = logger;
    }

    public Window CreateWindow(string? url = null, bool isPrivate = false)
    {
        var window = new MainWindow
        {
            Id = _nextWindowId++,
            IsPrivate = isPrivate
        };

        // Initialize the window with the URL
        if (window.DataContext is MainViewModel vm)
        {
            vm.InitializeForUrl(url ?? "compass:start", isPrivate);
        }

        _windows.Add(window);
        window.Closed += (s, e) => OnWindowClosed(window);

        WindowCreated?.Invoke(this, new WindowEventArgs { Window = window });
        _logger.LogInformation("Window created: {WindowId}", window.Id);

        return window;
    }

    public void CloseWindow(Window window)
    {
        if (_windows.Contains(window))
        {
            window.Close();
        }
    }

    public Window? GetWindowById(int id)
    {
        return _windows.FirstOrDefault(w => w.Id == id);
    }

    public void BringToFront(Window window)
    {
        if (_windows.Contains(window))
        {
            window.Activate();
        }
    }

    private void OnWindowClosed(Window window)
    {
        _windows.Remove(window);
        WindowClosed?.Invoke(this, new WindowEventArgs { Window = window });
        _logger.LogInformation("Window closed: {WindowId}", window.Id);
    }
}