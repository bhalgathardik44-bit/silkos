using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using Compass.Core;
using Compass.Services;
using Compass.ViewModels;
using Compass.Views;

namespace Compass;

public sealed partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    public static IHost Host { get; private set; } = null!;
    public static MainWindow? MainWindow { get; private set; }

    public App()
    {
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Host = CreateHostBuilder().Build();
        Services = Host.Services;

        MainWindow = Services.GetRequiredService<MainWindow>();
        MainWindow.Activate();

        var argsList = Environment.GetCommandLineArgs().Skip(1).ToArray();
        if (argsList.Length > 0)
        {
            var browserService = Services.GetRequiredService<IBrowserService>();
            browserService.HandleLaunchArguments(argsList);
        }
    }

    private static IHostBuilder CreateHostBuilder() =>
        Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration((context, config) =>
            {
                config.SetBasePath(AppContext.BaseDirectory);
                config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
            })
            .ConfigureServices((context, services) =>
            {
                // Windows
                services.AddSingleton<MainWindow>();
                
                // Core Services
                services.AddSingleton<IBrowserService, BrowserService>();
                services.AddSingleton<ITabManager, TabManager>();
                services.AddSingleton<IProfileManager, ProfileManager>();
                services.AddSingleton<ITabGroupService, TabGroupService>();
                services.AddSingleton<ISettingsService, SettingsService>();
                services.AddSingleton<IHistoryService, HistoryService>();
                services.AddSingleton<IBookmarkService, BookmarkService>();
                services.AddSingleton<IReadingListService, ReadingListService>();
                services.AddSingleton<IDownloadService, DownloadService>();
                services.AddSingleton<IContentBlockerService, ContentBlockerService>();
                services.AddSingleton<IFaviconService, FaviconService>();
                services.AddSingleton<IMotionService, MotionService>();
                services.AddSingleton<INotificationService, NotificationService>();
                services.AddSingleton<IWindowManager, WindowManager>();
                services.AddSingleton<IPasswordService, PasswordService>();

                // ViewModels
                services.AddSingleton<MainViewModel>();
                services.AddSingleton<ToolbarViewModel>();
                services.AddSingleton<SidebarViewModel>();
                services.AddSingleton<TabStripViewModel>();
                services.AddSingleton<SmartSearchViewModel>();
                services.AddSingleton<StartPageViewModel>();
                services.AddSingleton<TabOverviewViewModel>();
                services.AddSingleton<SettingsViewModel>();
            });

    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        var logger = Services?.GetService<Microsoft.Extensions.Logging.ILogger<App>>();
        logger?.LogCritical(e.Exception, "Unhandled exception");
    }
}

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(_ => new App());
    }
}