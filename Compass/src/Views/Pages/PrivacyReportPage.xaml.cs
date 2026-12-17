using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.Services;

namespace Compass.Views.Pages;

public sealed partial class PrivacyReportPage : Page
{
    public PrivacyReportPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var contentBlocker = (App.Current as App)?.Services.GetService<IContentBlockerService>();
        if (contentBlocker != null)
        {
            var data = contentBlocker.GetPrivacyReportData();
            DataContext = new PrivacyReportViewModel(data, contentBlocker);
        }
    }

    private void OnViewAllClick(object sender, RoutedEventArgs e)
    {
        // Show all trackers
    }

    private void OnUpdateListsClick(object sender, RoutedEventArgs e)
    {
        var contentBlocker = (App.Current as App)?.Services.GetService<IContentBlockerService>();
        contentBlocker?.UpdateListsAsync();
    }
}

public sealed partial class PrivacyReportViewModel : ObservableObject
{
    private readonly IContentBlockerService _contentBlocker;

    public PrivacyReportViewModel(PrivacyReportData data, IContentBlockerService contentBlocker)
    {
        _contentBlocker = contentBlocker;
        TotalTrackersBlocked = data.TotalTrackersBlocked;
        SitesWithTrackers = data.SitesWithTrackers;
        TrackersByCategory = data.TrackersByCategory
            .Select(kvp => new CategoryData { Key = kvp.Key, Value = kvp.Value, Color = GetColorForCategory(kvp.Key), Total = data.TotalTrackersBlocked })
            .ToList();
        TopTrackers = data.TopTrackers
            .Select((t, i) => new TrackerData 
            { 
                Rank = i + 1, 
                Domain = t.Domain, 
                Category = t.Category, 
                BlockCount = t.BlockCount, 
                Percentage = data.TotalTrackersBlocked > 0 ? (double)t.BlockCount / data.TotalTrackersBlocked : 0 
            })
            .ToList();
    }

    [ObservableProperty]
    public partial int TotalTrackersBlocked { get; set; }

    [ObservableProperty]
    public partial int SitesWithTrackers { get; set; }

    [ObservableProperty]
    public partial string BlockingSince { get; set; } = "2024";

    [ObservableProperty]
    public partial string LastListUpdate { get; set; } = "Today";

    [ObservableProperty]
    public partial List<CategoryData> TrackersByCategory { get; set; } = new();

    [ObservableProperty]
    public partial List<TrackerData> TopTrackers { get; set; } = new();

    [ObservableProperty]
    public partial bool BlockTrackers { get; set; } = true;

    [ObservableProperty]
    public partial bool BlockAds { get; set; } = false;

    [ObservableProperty]
    public partial bool HttpsOnlyMode { get; set; } = true;

    [ObservableProperty]
    public partial bool SendDoNotTrack { get; set; } = true;

    private static Microsoft.UI.Xaml.Media.Brush GetColorForCategory(string category)
    {
        return category switch
        {
            "Analytics" => (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryBrush"],
            "Advertising" => (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["WarningBrush"],
            "Social" => (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["InfoBrush"],
            _ => (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SuccessBrush"]
        };
    }
}

public partial class CategoryData : ObservableObject
{
    public string Key { get; set; } = string.Empty;
    public int Value { get; set; }
    public Microsoft.UI.Xaml.Media.Brush? Color { get; set; }
    public int Total { get; set; }
}

public partial class TrackerData : ObservableObject
{
    public int Rank { get; set; }
    public string Domain { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int BlockCount { get; set; }
    public double Percentage { get; set; }
}

// Reusable ToggleSetting control
public sealed class ToggleSetting : UserControl
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsOn { get; set; }

    public ToggleSetting()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new ColumnDefinition { Width = GridLength.Star }, new ColumnDefinition { Width = GridLength.Auto } }, ColumnSpacing = 12 };
        var stack = new StackPanel { Spacing = 4 };
        var title = new TextBlock { Text = Title, Style = (Style)Application.Current.Resources["BodyMediumTextStyle"] };
        var desc = new TextBlock { Text = Description, Style = (Style)Application.Current.Resources["BodySmallTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"] };
        stack.Children.Add(title);
        stack.Children.Add(desc);
        Grid.SetColumn(stack, 0);
        grid.Children.Add(stack);

        var toggle = new ToggleSwitch { IsOn = IsOn, Style = (Style)Application.Current.Resources["SafariToggleSwitchStyle"] };
        toggle.RegisterPropertyChangedCallback(ToggleSwitch.IsOnProperty, (s, dp) => IsOn = toggle.IsOn);
        Grid.SetColumn(toggle, 1);
        grid.Children.Add(toggle);

        Content = grid;
    }
}