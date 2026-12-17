using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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

        if (tab.Url.StartsWith("compass:"))
        {
            ShowInternalPage(tab.Url);
            return;
        }

        if (!_webViews.TryGetValue(tab, out var webView))
        {
            webView = CreateWebViewForTab(tab);
            _webViews[tab] = webView;
        }

        _currentWebView = webView;
        WebViewHost.Child = webView;
        webView.Visibility = Visibility.Visible;
        InternalPageFrame.Visibility = Visibility.Collapsed;
        LoadingOverlay.Visibility = Visibility.Collapsed;
        ErrorOverlay.Visibility = Visibility.Collapsed;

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
        };

        _ = InitializeWebViewAsync(webView, tab);

        return webView;
    }

    private async Task InitializeWebViewAsync(WebView2 webView, Tab tab)
    {
        try
        {
            var tabManager = (App.Current as App)?.Services.GetRequiredService<ITabManager>();
            if (tabManager is TabManager tm)
            {
                var environment = tm.GetEnvironment(tab.IsPrivate);
                await webView.EnsureCoreWebView2Async(environment);
            }
            else
            {
                await webView.EnsureCoreWebView2Async();
            }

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

        var settings = coreWebView2.Settings;
        settings.IsScriptEnabled = true;
        settings.AreDefaultScriptDialogsEnabled = true;
        settings.AreDefaultContextMenusEnabled = true;
        settings.AreDevToolsEnabled = true;
        settings.IsZoomControlEnabled = true;
        settings.IsBuiltInErrorPageEnabled = false;
        settings.IsSwipeNavigationEnabled = false;

        if (tab.IsPrivate)
        {
            settings.IsCookieEnabled = false;
        }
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
        return Models.PermissionState.Ask;
    }

    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        var browserService = (App.Current as App)?.Services.GetRequiredService<IBrowserService>();
        browserService?.CreateNewWindow(e.Uri);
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
        var contentBlocker = (App.Current as App)?.Services.GetRequiredService<IContentBlockerService>();
        if (contentBlocker != null && contentBlocker.ShouldBlockRequest(e.Request.Uri))
        {
            e.Response = null; // Cancel request
        }
    }

    private void ShowStartPage()
    {
        InternalPageFrame.Navigate(typeof(Views.Pages.StartPage));
        InternalPageFrame.Visibility = Visibility.Visible;
        WebViewHost.Child = null;
        LoadingOverlay.Visibility = Visibility.Collapsed;
        ErrorOverlay.Visibility = Visibility.Collapsed;
    }

    private void ShowInternalPage(string url)
    {
        var pageType = url switch
        {
            "compass:start" => typeof(Views.Pages.StartPage),
            "compass:settings" => typeof(Views.Pages.SettingsPage),
            "compass:history" => typeof(Views.Pages.HistoryPage),
            "compass:bookmarks" => typeof(Views.Pages.BookmarksPage),
            "compass:reading-list" => typeof(Views.Pages.ReadingListPage),
            "compass:downloads" => typeof(Views.Pages.DownloadsPage),
            "compass:privacy-report" => typeof(Views.Pages.PrivacyReportPage),
            "compass:motion-lab" => typeof(Views.Pages.MotionLabPage),
            _ => typeof(Views.Pages.StartPage)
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
            _currentWebView.CoreWebView2.Find("", 0);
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

    public void RegisterController(Tab tab, CoreWebView2Controller controller)
    {
        _controllers[tab.Id] = controller;
    }
}