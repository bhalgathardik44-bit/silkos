using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Compass.Core;
using Compass.Models;
using Compass.Views;

namespace Compass.Services;

public sealed class BrowserService : IBrowserService
{
    private readonly ILogger<BrowserService> _logger;
    private readonly IWindowManager _windowManager;
    private readonly ITabManager _tabManager;

    public BrowserService(
        ILogger<BrowserService> logger,
        IWindowManager windowManager,
        ITabManager tabManager)
    {
        _logger = logger;
        _windowManager = windowManager;
        _tabManager = tabManager;
    }

    public void HandleLaunchArguments(string[] args)
    {
        var urls = args.Where(a => !a.StartsWith("-")).ToList();
        var isPrivate = args.Contains("--private") || args.Contains("-p");

        if (urls.Count > 0)
        {
            foreach (var url in urls)
            {
                CreateNewTab(url, isPrivate);
            }
        }
        else
        {
            // Ensure at least one window exists
            if (!_windowManager.Windows.Any())
            {
                CreateNewWindow(isPrivate: isPrivate);
            }
        }
    }

    public void CreateNewWindow(string? url = null, bool isPrivate = false)
    {
        var window = _windowManager.CreateWindow(url, isPrivate);
        window.Activate();
        
        _logger.LogInformation("Created new window {WindowId} (Private: {IsPrivate})", window.Id, isPrivate);
    }

    public void CreateNewTab(string? url = null, bool isPrivate = false, bool background = false)
    {
        var activeWindow = _windowManager.Windows.FirstOrDefault(w => w.IsActive) 
            ?? _windowManager.Windows.FirstOrDefault();

        if (activeWindow == null)
        {
            CreateNewWindow(url, isPrivate);
            return;
        }

        if (activeWindow is MainWindow mainWindow && mainWindow.DataContext is MainViewModel vm)
        {
            var tab = vm.TabManager.CreateTab(url ?? "compass:start", isPrivate);
            
            if (!background)
            {
                vm.TabManager.ActivateTab(tab);
            }
        }
    }

    public void CloseWindow(Window window)
    {
        _windowManager.CloseWindow(window);
    }
}