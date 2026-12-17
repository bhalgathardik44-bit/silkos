using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Compass.Core;
using Compass.Models;
using Compass.Services;
using Compass.Views;
using Compass.ViewModels;

namespace Compass.Services;

public sealed class BrowserService : IBrowserService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<BrowserService> _logger;
    private readonly IWindowManager _windowManager;
    private readonly ISettingsService _settings;

    public BrowserService(
        IServiceProvider services,
        ILogger<BrowserService> logger,
        IWindowManager windowManager,
        ISettingsService settings)
    {
        _services = services;
        _logger = logger;
        _windowManager = windowManager;
        _settings = settings;
    }

    public void HandleLaunchArguments(string[] args)
    {
        var urls = new List<string>();
        bool isPrivate = false;
        bool newWindow = false;

        for (int i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg.Equals("--private", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("-p", StringComparison.OrdinalIgnoreCase))
            {
                isPrivate = true;
            }
            else if (arg.Equals("--new-window", StringComparison.OrdinalIgnoreCase) ||
                     arg.Equals("-n", StringComparison.OrdinalIgnoreCase))
            {
                newWindow = true;
            }
            else if (!arg.StartsWith("-"))
            {
                urls.Add(arg);
            }
        }

        if (urls.Count == 0)
        {
            urls.Add("compass:start");
        }

        if (newWindow || _windowManager.Windows.Count == 0)
        {
            foreach (var url in urls)
            {
                _windowManager.CreateWindow(url, isPrivate);
            }
        }
        else
        {
            var mainWindow = _windowManager.Windows.FirstOrDefault();
            if (mainWindow is MainWindow mw)
            {
                var tabManager = _services.GetRequiredService<ITabManager>();
                foreach (var url in urls)
                {
                    tabManager.CreateTab(url, isPrivate);
                }
            }
        }
    }

    public void CreateNewWindow(string? url = null, bool isPrivate = false)
    {
        _windowManager.CreateWindow(url ?? "compass:start", isPrivate);
    }

    public void CreateNewTab(string? url = null, bool isPrivate = false, bool background = false)
    {
        var mainWindow = _windowManager.Windows.OfType<MainWindow>().FirstOrDefault();
        if (mainWindow?.DataContext is MainViewModel vm)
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