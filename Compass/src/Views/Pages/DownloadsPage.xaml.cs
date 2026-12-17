using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.Models;
using Compass.Services;

namespace Compass.Views.Pages;

public sealed partial class DownloadsPage : Page
{
    public DownloadsPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Initialize
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        // Filter downloads
    }

    private void OnOpenFolderClick(object sender, RoutedEventArgs e)
    {
        var downloadPath = (App.Current as App)?.Services.GetService<ISettingsService>()?.DownloadPath;
        if (!string.IsNullOrEmpty(downloadPath))
        {
            Windows.System.Launcher.LaunchFolderPathAsync(downloadPath);
        }
    }

    private void OnClearCompletedClick(object sender, RoutedEventArgs e)
    {
        var downloadService = (App.Current as App)?.Services.GetService<IDownloadService>();
        downloadService?.ClearCompletedDownloads();
    }
}

// Inline DownloadItemControl for reuse
public sealed class DownloadItemControl : UserControl
{
    public DownloadItemControl()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = GridLength.Star }, new ColumnDefinition { Width = GridLength.Auto } }, ColumnSpacing = 12, RowDefinitions = new RowDefinitionCollection { new RowDefinition { Height = GridLength.Auto }, new RowDefinition { Height = GridLength.Auto } }, RowSpacing = 8 };
        grid.Padding = new Thickness(4, 8);

        // File Icon
        var iconGrid = new Grid { Width = 48, Height = 48, VerticalAlignment = VerticalAlignment.Top, CornerRadius = new CornerRadius(8) };
        iconGrid.Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SurfaceVariantBrush"];
        var icon = new FontIcon { Glyph = "\uE8A4", FontSize = 20, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"], HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        iconGrid.Children.Add(icon);
        Grid.SetColumn(iconGrid, 0);
        Grid.SetRowSpan(iconGrid, 2);
        grid.Children.Add(iconGrid);

        // File Info
        var infoStack = new StackPanel { Spacing = 4, MinWidth = 0 };
        var title = new TextBlock { Style = (Style)Application.Current.Resources["BodyMediumTextStyle"], TextTrimming = TextTrimming.CharacterEllipsis };
        title.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("FileName"), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        var url = new TextBlock { Style = (Style)Application.Current.Resources["CaptionTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"], TextTrimming = TextTrimming.CharacterEllipsis };
        url.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("Url"), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        infoStack.Children.Add(title);
        infoStack.Children.Add(url);
        Grid.SetColumn(infoStack, 1);
        Grid.SetRow(infoStack, 0);
        grid.Children.Add(infoStack);

        // Actions
        var actionsStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Top };
        var pauseBtn = new Button { Style = (Style)Application.Current.Resources["ToolbarButtonStyle"], Width = 28, Height = 28, Padding = new Thickness(0), ToolTipService.ToolTip = "Pause" };
        pauseBtn.Content = new FontIcon { Glyph = "\uE769", FontSize = 12 };
        pauseBtn.SetBinding(Button.VisibilityProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("IsInProgress"), Converter = Application.Current.Resources["BoolToVisConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        pauseBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is DownloadItem d) { var svc = (App.Current as App)?.Services.GetService<IDownloadService>(); svc?.PauseDownload(d); } };
        actionsStack.Children.Add(pauseBtn);

        var resumeBtn = new Button { Style = (Style)Application.Current.Resources["ToolbarButtonStyle"], Width = 28, Height = 28, Padding = new Thickness(0), ToolTipService.ToolTip = "Resume" };
        resumeBtn.Content = new FontIcon { Glyph = "\uE768", FontSize = 12 };
        resumeBtn.SetBinding(Button.VisibilityProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("IsPaused"), Converter = Application.Current.Resources["BoolToVisConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        resumeBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is DownloadItem d) { var svc = (App.Current as App)?.Services.GetService<IDownloadService>(); svc?.ResumeDownload(d); } };
        actionsStack.Children.Add(resumeBtn);

        var cancelBtn = new Button { Style = (Style)Application.Current.Resources["ToolbarButtonStyle"], Width = 28, Height = 28, Padding = new Thickness(0), ToolTipService.ToolTip = "Cancel" };
        cancelBtn.Content = new FontIcon { Glyph = "\uE711", FontSize = 12 };
        cancelBtn.SetBinding(Button.VisibilityProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("CanCancel"), Converter = Application.Current.Resources["BoolToVisConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        cancelBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is DownloadItem d) { var svc = (App.Current as App)?.Services.GetService<IDownloadService>(); svc?.CancelDownload(d); } };
        actionsStack.Children.Add(cancelBtn);

        var openBtn = new Button { Style = (Style)Application.Current.Resources["ToolbarButtonStyle"], Width = 28, Height = 28, Padding = new Thickness(0), ToolTipService.ToolTip = "Open" };
        openBtn.Content = new FontIcon { Glyph = "\uE73E", FontSize = 12 };
        openBtn.SetBinding(Button.VisibilityProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("IsCompleted"), Converter = Application.Current.Resources["BoolToVisConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        openBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is DownloadItem d) { var svc = (App.Current as App)?.Services.GetService<IDownloadService>(); svc?.OpenDownload(d); } };
        actionsStack.Children.Add(openBtn);

        var showBtn = new Button { Style = (Style)Application.Current.Resources["ToolbarButtonStyle"], Width = 28, Height = 28, Padding = new Thickness(0), ToolTipService.ToolTip = "Show in Folder" };
        showBtn.Content = new FontIcon { Glyph = "\uE838", FontSize = 12 };
        showBtn.SetBinding(Button.VisibilityProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("IsCompleted"), Converter = Application.Current.Resources["BoolToVisConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        showBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is DownloadItem d) { var svc = (App.Current as App)?.Services.GetService<IDownloadService>(); svc?.ShowInFolder(d); } };
        actionsStack.Children.Add(showBtn);

        var removeBtn = new Button { Style = (Style)Application.Current.Resources["ToolbarButtonStyle"], Width = 28, Height = 28, Padding = new Thickness(0), ToolTipService.ToolTip = "Remove" };
        removeBtn.Content = new FontIcon { Glyph = "\uE711", FontSize = 12 };
        removeBtn.SetBinding(Button.VisibilityProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("IsCompletedOrFailed"), Converter = Application.Current.Resources["BoolToVisConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        removeBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is DownloadItem d) { var svc = (App.Current as App)?.Services.GetService<IDownloadService>(); svc?.RemoveDownload(d); } };
        actionsStack.Children.Add(removeBtn);

        Grid.SetColumn(actionsStack, 2);
        Grid.SetRowSpan(actionsStack, 2);
        grid.Children.Add(actionsStack);

        // Progress Bar
        var progressBar = new ProgressBar { Height = 6, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryBrush"], Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0), Style = (Style)Application.Current.Resources["SafariProgressBarStyle"] };
        progressBar.SetBinding(ProgressBar.ValueProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("Progress"), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        progressBar.Maximum = 1;
        progressBar.SetBinding(ProgressBar.VisibilityProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("IsInProgressOrPaused"), Converter = Application.Current.Resources["BoolToVisConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        Grid.SetColumn(progressBar, 1);
        Grid.SetRow(progressBar, 1);
        grid.Children.Add(progressBar);

        // Status Text
        var statusText = new TextBlock { Style = (Style)Application.Current.Resources["CaptionTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"], VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, MinWidth = 80, TextAlignment = TextAlignment.Right };
        statusText.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("StatusText"), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        Grid.SetColumn(statusText, 2);
        Grid.SetRow(statusText, 1);
        grid.Children.Add(statusText);

        // Separator
        var separator = new Border { BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"], BorderThickness = new Thickness(0,0,0,1), Margin = new Thickness(0,8,0,0) };
        Grid.SetColumn(separator, 0);
        Grid.SetColumnSpan(separator, 3);
        Grid.SetRow(separator, 2);
        // Note: This needs to be added to a parent container that supports row 2

        Content = grid;
    }
}