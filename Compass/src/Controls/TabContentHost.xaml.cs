using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Compass.Models;
using Compass.Services;
using Compass.ViewModels;

namespace Compass.Controls;

public sealed partial class TabContentHost : UserControl
{
    public TabStripViewModel ViewModel { get; set; } = null!;
    public ITabManager TabManager { get; set; } = null!;

    private readonly Dictionary<Tab, WebView2> _webViews = new();
    private readonly Dictionary<Tab, CoreWebView2Controller> _controllers = new();
    private Tab? _currentTab;
    private WebView2? _currentWebView;
    private CoreWebView2Controller? _currentController;

    public TabContentHost()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is TabStripViewModel vm)
        {
            ViewModel = vm;
            ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TabStripViewModel.ActiveTabViewModel))
        {
            SwitchToTab(ViewModel.ActiveTabViewModel?.Tab);
        }
    }

    public void SwitchToTab(Tab? tab)
    {
        if (tab == _currentTab) return;

        // Hide current WebView
        if (_currentWebView != null)
        {
            _currentWebView.Visibility = Visibility.Collapsed;
            WebViewHost.Child = null;
        }

        _currentTab = tab;

        if (tab == null)
        {
            ShowStartPage();
            return;
        }

        // Check if it's an internal page
        if (tab.Url.StartsWith("compass:"))
        {
            ShowInternalPage(tab.Url);
            return;
        }

        // Get or create WebView2 for this tab
        if (!_webViews.TryGetValue(tab, out var webView))
        {
            webView = CreateWebViewForTab(tab);
            _webViews[tab] = webView;
        }

        // Show the WebView
        _currentWebView = webView;
        WebViewHost.Child = webView;
        webView.Visibility = Visibility.Visible;
        InternalPageFrame.Visibility = Visibility.Collapsed;
        LoadingOverlay.Visibility = Visibility.Collapsed;
        ErrorOverlay.Visibility = Visibility.Collapsed;

        // Navigate if needed
        if (webView.CoreWebView2 != null && webView.CoreWebView2.Source != tab.Url)
        {
            webView.CoreWebView2.Navigate(tab.Url);
        }
    }

    private WebView2 CreateWebViewForTab(Tab tab)
    {
        var webView = new WebView2
        {
            DefaultBackgroundColor = System.Drawing.Color.Transparent,
            CreationProperties = new CoreWebView2CreationProperties
            {
                // Will be set based on tab.IsPrivate
            }
        };

        // Initialize WebView2 asynchronously
        _ = InitializeWebViewAsync(webView, tab);

        return webView;
    }

    private async Task InitializeWebViewAsync(WebView2 webView, Tab tab)
    {
        try
        {
            var browserService = (App.Current as App)?.Services.GetRequiredService<IBrowserService>();
            var tabManager = (App.Current as App)?.Services.GetRequiredService<ITabManager>();
            
            // Get the appropriate environment (private vs normal)
            // This would come from the TabManager's environments
            // For now, use a simple initialization
            
            await webView.EnsureCoreWebView2Async();
            
            if (webView.CoreWebView2 != null)
            {
                ConfigureWebView(webView.CoreWebView2, tab);
                webView.CoreWebView2.Navigate(tab.Url);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to initialize WebView2: {ex.Message}");
            ShowError("Failed to initialize browser engine", ex.Message);
        }
    }

    private void ConfigureWebView(CoreWebView2 coreWebView2, Tab tab)
    {
        // Navigation events
        coreWebView2.NavigationStarting += OnNavigationStarting;
        coreWebView2.NavigationCompleted += OnNavigationCompleted;
        coreWebView2.SourceChanged += OnSourceChanged;
        coreWebView2.DocumentTitleChanged += OnDocumentTitleChanged;
        coreWebView2.WebMessageReceived += OnWebMessageReceived;
        coreWebView2.PermissionRequested += OnPermissionRequested;
        coreWebView2.NewWindowRequested += OnNewWindowRequested;
        coreWebView2.DownloadStarting += OnDownloadStarting;
        coreWebView2.ContainsFullScreenElementChanged += OnContainsFullScreenElementChanged;
        coreWebView2.WebResourceResponseReceived += OnWebResourceResponseReceived;

        // Settings
        var settings = coreWebView2.Settings;
        settings.IsScriptEnabled = true;
        settings.AreDefaultScriptDialogsEnabled = true;
        settings.AreDefaultContextMenusEnabled = true;
        settings.AreDevToolsEnabled = true; // Controlled by settings
        settings.IsZoomControlEnabled = true;
        settings.IsBuiltInErrorPageEnabled = false; // We handle errors ourselves
        settings.IsSwipeNavigationEnabled = false;

        // Content blocking
        // Would integrate with ContentBlockerService here

        // User agent
        // coreWebView2.Settings.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36 Compass/1.0";
    }

    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (_currentTab == null) return;

        _currentTab.IsLoading = true;
        _currentTab.LoadProgress = 0;
        _currentTab.ErrorMessage = null;
        
        DispatcherQueue.TryEnqueue(() =>
        {
            LoadingOverlay.Visibility = Visibility.Visible;
            LoadingText.Text = "Loading...";
            ErrorOverlay.Visibility = Visibility.Collapsed;
        });
    }

    private void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (_currentTab == null) return;

        _currentTab.IsLoading = false;
        _currentTab.LoadProgress = 1;
        _currentTab.CanGoBack = _currentWebView?.CoreWebView2?.CanGoBack ?? false;
        _currentTab.CanGoForward = _currentWebView?.CoreWebView2?.CanGoForward ?? false;

        if (!e.IsSuccess)
        {
            _currentTab.State = Models.TabState.Error;
            _currentTab.ErrorMessage = e.WebErrorStatus.ToString();
            ShowError("Navigation failed", $"Error: {e.WebErrorStatus}");
        }
        else
        {
            _currentTab.State = Models.TabState.Loaded;
            
            // Update history
            var historyService = (App.Current as App)?.Services.GetRequiredService<IHistoryService>();
            if (historyService != null && _currentTab != null)
            {
                _ = historyService.AddVisitAsync(_currentTab.Url, _currentTab.Title, DateTime.UtcNow, _currentTab.ProfileId);
            }
        }

        DispatcherQueue.TryEnqueue(() =>
        {
            LoadingOverlay.Visibility = Visibility.Collapsed;
        });
    }

    private void OnSourceChanged(object? sender, CoreWebView2SourceChangedEventArgs e)
    {
        if (_currentTab == null) return;

        var source = _currentWebView?.CoreWebView2?.Source ?? string.Empty;
        _currentTab.Url = source;
        
        // Update Smart Search
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel vm)
        {
            vm.SmartSearchViewModel.UpdateForTab(_currentTab);
        }
    }

    private void OnDocumentTitleChanged(object? sender, CoreWebView2DocumentTitleChangedEventArgs e)
    {
        if (_currentTab == null) return;

        var title = _currentWebView?.CoreWebView2?.DocumentTitle ?? string.Empty;
        _currentTab.Title = string.IsNullOrWhiteSpace(title) ? "New Tab" : title;
    }

    private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        // Handle messages from internal pages
    }

    private void OnPermissionRequested(object? sender, CoreWebView2PermissionRequestedEventArgs e)
    {
        // Handle permission requests
        var state = GetSitePermissionState(e.PermissionKind, _currentTab?.Url);
        e.State = state switch
        {
            Models.PermissionState.Allow => CoreWebView2PermissionState.Allow,
            Models.PermissionState.Block => CoreWebView2PermissionState.Deny,
            _ => CoreWebView2PermissionState.Default
        };
    }

    private Models.PermissionState GetSitePermissionState(CoreWebView2PermissionKind kind, string? url)
    {
        // Would check SiteSettings from database
        return Models.PermissionState.Ask;
    }

    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        var newWindow = (App.Current as App)?.Services.GetRequiredService<IBrowserService>();
        newWindow?.CreateNewWindow(e.Uri);
    }

    private void OnDownloadStarting(object? sender, CoreWebView2DownloadStartingEventArgs e)
    {
        var downloadService = (App.Current as App)?.Services.GetRequiredService<IDownloadService>();
        if (downloadService != null && _currentTab != null)
        {
            var downloadItem = downloadService.StartDownloadAsync(e.DownloadOperation.Uri, e.DownloadOperation.ResultFileName).GetAwaiter().GetResult();
            downloadService.RegisterDownloadOperation(downloadItem.Id, e.DownloadOperation);
        }
    }

    private void OnContainsFullScreenElementChanged(object? sender, object e)
    {
        // Handle fullscreen
    }

    private void OnWebResourceResponseReceived(object? sender, CoreWebView2WebResourceResponseReceivedEventArgs e)
    {
        // Could be used for content blocking stats
    }

    private void ShowStartPage()
    {
        InternalPageFrame.Navigate(typeof(Views.StartPage));
        InternalPageFrame.Visibility = Visibility.Visible;
        WebViewHost.Child = null;
        LoadingOverlay.Visibility = Visibility.Collapsed;
        ErrorOverlay.Visibility = Visibility.Collapsed;
    }

    private void ShowInternalPage(string url)
    {
        var pageType = url switch
        {
            "compass:start" => typeof(Views.StartPage),
            "compass:settings" => typeof(Views.SettingsPage),
            "compass:history" => typeof(Views.HistoryPage),
            "compass:bookmarks" => typeof(Views.BookmarksPage),
            "compass:reading-list" => typeof(Views.ReadingListPage),
            "compass:downloads" => typeof(Views.DownloadsPage),
            "compass:privacy-report" => typeof(Views.PrivacyReportPage),
            _ => typeof(Views.StartPage)
        };

        InternalPageFrame.Navigate(pageType);
        InternalPageFrame.Visibility = Visibility.Visible;
        WebViewHost.Child = null;
        LoadingOverlay.Visibility = Visibility.Collapsed;
        ErrorOverlay.Visibility = Visibility.Collapsed;
    }

    private void ShowError(string title, string message)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            ErrorTitle.Text = title;
            ErrorMessage.Text = message;
            ErrorOverlay.Visibility = Visibility.Visible;
            LoadingOverlay.Visibility = Visibility.Collapsed;
            InternalPageFrame.Visibility = Visibility.Collapsed;
            WebViewHost.Child = null;
        });
    }

    private void OnRetryClick(object sender, RoutedEventArgs e)
    {
        if (_currentWebView?.CoreWebView2 != null && _currentTab != null)
        {
            _currentWebView.CoreWebView2.Reload();
        }
    }

    private void OnGoBackClick(object sender, RoutedEventArgs e)
    {
        if (_currentWebView?.CoreWebView2 != null && _currentWebView.CoreWebView2.CanGoBack)
        {
            _currentWebView.CoreWebView2.GoBack();
        }
    }

    public void ShowFindBar()
    {
        FindBar.Visibility = Visibility.Visible;
        FindTextBox.Focus(FocusState.Programmatic);
    }

    public void HideFindBar()
    {
        FindBar.Visibility = Visibility.Collapsed;
        if (_currentWebView?.CoreWebView2 != null)
        {
            _currentWebView.CoreWebView2.Find("", 0); // Clear find
        }
    }

    private void OnFindKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (_currentWebView?.CoreWebView2 == null) return;

        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            var findOptions = e.KeyModifiers.HasFlag(Windows.System.VirtualKeyModifiers.Shift) 
                ? CoreWebView2FindOptions.Previous 
                : CoreWebView2FindOptions.None;
            _currentWebView.CoreWebView2.Find(FindTextBox.Text, findOptions);
        }
        else if (e.Key == Windows.System.VirtualKey.Escape)
        {
            HideFindBar();
        }
    }

    private void OnFindNextClick(object sender, RoutedEventArgs e)
    {
        _currentWebView?.CoreWebView2?.Find(FindTextBox.Text, CoreWebView2FindOptions.None);
    }

    private void OnFindPreviousClick(object sender, RoutedEventArgs e)
    {
        _currentWebView?.CoreWebView2?.Find(FindTextBox.Text, CoreWebView2FindOptions.Previous);
    }

    private void OnFindCloseClick(object sender, RoutedEventArgs e)
    {
        HideFindBar();
    }

    // Tab methods
    public void GoBack()
    {
        _currentWebView?.CoreWebView2?.GoBack();
    }

    public void GoForward()
    {
        _currentWebView?.CoreWebView2?.GoForward();
    }

    public void Reload()
    {
        _currentWebView?.CoreWebView2?.Reload();
    }

    public void Stop()
    {
        _currentWebView?.CoreWebView2?.Stop();
    }

    public void Navigate(string url)
    {
        if (_currentWebView?.CoreWebView2 != null)
        {
            _currentWebView.CoreWebView2.Navigate(url);
        }
    }

    public async Task<byte[]?> CaptureThumbnailAsync()
    {
        if (_currentWebView?.CoreWebView2 != null)
        {
            try
            {
                var stream = await _currentWebView.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png);
                var buffer = new byte[stream.Size];
                using var reader = new Windows.Storage.Streams.DataReader(stream);
                await reader.LoadAsync((uint)stream.Size);
                reader.ReadBytes(buffer);
                return buffer;
            }
            catch
            {
                return null;
            }
        }
        return null;
    }

    public void Suspend()
    {
        if (_currentController != null)
        {
            _currentController.TrySuspend();
        }
    }

    public void Resume()
    {
        // WebView2 resumes automatically when shown
    }
}