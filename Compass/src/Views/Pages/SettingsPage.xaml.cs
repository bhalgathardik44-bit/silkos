using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.ViewModels;
using Compass.Models;

namespace Compass.Views.Pages;

public sealed partial class SettingsPage : Page
{
    private SettingsNavItem? _selectedNavItem;

    public SettingsPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            // Initialize combo boxes
            ThemeCombo.SelectedIndex = vm.Theme switch
            {
                AppTheme.Light => 1,
                AppTheme.Dark => 2,
                _ => 0
            };
            ToolbarLayoutCombo.SelectedIndex = vm.ToolbarLayout == ToolbarLayout.Separate ? 1 : 0;
            SearchEngineCombo.SelectedIndex = vm.DefaultSearchEngine switch
            {
                "Google" => 1,
                "Bing" => 2,
                "Brave" => 3,
                _ => 0
            };
            TrackerListUrlBox.Text = vm.TrackerListUrl;
            DownloadPathBox.Text = vm.DownloadPath;
        }
    }

    private void OnNavClick(object sender, RoutedEventArgs e)
    {
        if (sender is SettingsNavItem item)
        {
            if (_selectedNavItem != null)
            {
                _selectedNavItem.IsSelected = false;
            }
            _selectedNavItem = item;
            item.IsSelected = true;

            ShowSection(item.Tag as string);
        }
    }

    private void ShowSection(string? tag)
    {
        var sections = new[]
        {
            GeneralSection, SearchSection, TabsSection, PrivacySection, 
            DownloadsSection, ExtensionsSection, MotionSection, 
            ProfilesSection, ClearDataSection, AboutSection
        };

        foreach (var section in sections)
        {
            section.Visibility = section.Tag as string == tag ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void OnThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox combo && combo.SelectedItem is ComboBoxItem item)
        {
            var theme = item.Tag as string;
            if (DataContext is SettingsViewModel vm)
            {
                vm.Theme = theme switch
                {
                    "Light" => AppTheme.Light,
                    "Dark" => AppTheme.Dark,
                    _ => AppTheme.System
                };
            }
        }
    }

    private void OnToolbarLayoutChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox combo && combo.SelectedItem is ComboBoxItem item)
        {
            var layout = item.Tag as string;
            if (DataContext is SettingsViewModel vm)
            {
                vm.ToolbarLayout = layout == "Separate" ? ToolbarLayout.Separate : ToolbarLayout.Unified;
            }
        }
    }

    private void OnSearchEngineChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox combo && combo.SelectedItem is ComboBoxItem item)
        {
            var engine = item.Tag as string;
            if (DataContext is SettingsViewModel vm)
            {
                vm.DefaultSearchEngine = engine ?? "DuckDuckGo";
            }
        }
    }

    private void OnUpdateBlockerListsClick(object sender, RoutedEventArgs e)
    {
        var contentBlocker = (App.Current as App)?.Services.GetService<IContentBlockerService>();
        contentBlocker?.UpdateListsAsync();
    }

    private void OnChangeDownloadPathClick(object sender, RoutedEventArgs e)
    {
        // Show folder picker
    }

    private void OnOpenExtensionsStoreClick(object sender, RoutedEventArgs e)
    {
        // Open extensions page
    }

    private void OnOpenMotionLabClick(object sender, RoutedEventArgs e)
    {
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel vm)
        {
            vm.TabManager.CreateTab("compass:motion-lab");
        }
    }

    private void OnAddProfileClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm && !string.IsNullOrWhiteSpace(NewProfileNameBox.Text))
        {
            vm.CreateProfileCommand.Execute(null);
            NewProfileNameBox.Text = string.Empty;
        }
    }

    private void OnClearHistoryClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            vm.ClearHistoryCommand.Execute(null);
        }
    }

    private void OnClearCookiesClick(object sender, RoutedEventArgs e)
    {
        // Clear cookies
    }

    private void OnClearCacheClick(object sender, RoutedEventArgs e)
    {
        // Clear cache
    }

    private void OnManagePasswordsClick(object sender, RoutedEventArgs e)
    {
        // Open passwords page
    }

    private void OnClearAllDataClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            vm.ClearAllDataCommand.Execute(null);
        }
    }
}

// Reusable Settings UI Components
public sealed class SettingsNavItem : Button
{
    public string Label { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }
    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(SettingsNavItem), new PropertyMetadata(false, OnIsSelectedChanged));

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SettingsNavItem item)
        {
            item.UpdateVisualState();
        }
    }

    public SettingsNavItem()
    {
        Style = (Style)Application.Current.Resources["SettingsNavItemStyle"];
        Content = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = GridLength.Star } }, ColumnSpacing = 12 };
        var icon = new FontIcon { Glyph = Icon, FontSize = 16, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(icon, 0);
        ((Grid)Content).Children.Add(icon);
        var label = new TextBlock { Text = Label, Style = (Style)Application.Current.Resources["BodyMediumTextStyle"], VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(label, 1);
        ((Grid)Content).Children.Add(label);
    }

    private void UpdateVisualState()
    {
        VisualStateManager.GoToState(this, IsSelected ? "Selected" : "Normal", true);
    }
}

public sealed class SettingsSection : Border
{
    public string Header { get; set; } = string.Empty;

    public SettingsSection()
    {
        Style = (Style)Application.Current.Resources["SettingsSectionStyle"];
        Child = new StackPanel { Spacing = 16 };
    }
}

public sealed class SettingsGroup : Border
{
    public string Header { get; set; } = string.Empty;

    public SettingsGroup()
    {
        Style = (Style)Application.Current.Resources["SettingsGroupStyle"];
        Child = new StackPanel { Spacing = 12 };
    }
}

public sealed class SettingRow : Grid
{
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public SettingRow()
    {
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        ColumnSpacing = 24;
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowSpacing = 4;

        var label = new TextBlock { Text = Label, Style = (Style)Application.Current.Resources["BodyMediumTextStyle"], VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(label, 0);
        Grid.SetRow(label, 0);
        Children.Add(label);

        if (!string.IsNullOrEmpty(Description))
        {
            var desc = new TextBlock { Text = Description, Style = (Style)Application.Current.Resources["CaptionTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"], VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(desc, 0);
            Grid.SetRow(desc, 1);
            Children.Add(desc);
        }
    }
}

public sealed class ProfileItemControl : Border
{
    public ProfileItemControl()
    {
        Style = (Style)Application.Current.Resources["ProfileItemStyle"];
        Padding = new Thickness(16);
        CornerRadius = new CornerRadius(8);
        Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SurfaceVariantBrush"];
        BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"];
        BorderThickness = new Thickness(1);

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = GridLength.Star }, new ColumnDefinition { Width = GridLength.Auto } }, ColumnSpacing = 12 };
        
        var avatar = new Ellipse { Width = 40, Height = 40, Stroke = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"], StrokeThickness = 1 };
        Grid.SetColumn(avatar, 0);
        grid.Children.Add(avatar);

        var info = new StackPanel { Spacing = 2 };
        var name = new TextBlock { Style = (Style)Application.Current.Resources["BodyMediumTextStyle"], FontWeight = Microsoft.UI.Text.FontWeights.Medium };
        name.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("Name"), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        var status = new TextBlock { Style = (Style)Application.Current.Resources["CaptionTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"] };
        status.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("IsActive"), Converter = new ProfileStatusConverter(), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        info.Children.Add(name);
        info.Children.Add(status);
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        var switchBtn = new Button { Style = (Style)Application.Current.Resources["SecondaryButtonStyle"], Content = "Switch", Padding = new Thickness(12, 4) };
        switchBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is Profile p) { var vm = (App.Current as App)?.Services.GetService<SettingsViewModel>(); vm?.SwitchProfileCommand.Execute(p); } };
        actions.Children.Add(switchBtn);
        var deleteBtn = new Button { Style = (Style)Application.Current.Resources["ToolbarButtonStyle"], Width = 32, Height = 32, Padding = new Thickness(0), ToolTipService.ToolTip = "Delete" };
        deleteBtn.Content = new FontIcon { Glyph = "\uE711", FontSize = 12 };
        deleteBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is Profile p) { var vm = (App.Current as App)?.Services.GetService<SettingsViewModel>(); vm?.DeleteProfileCommand.Execute(p); } };
        actions.Children.Add(deleteBtn);
        Grid.SetColumn(actions, 2);
        grid.Children.Add(actions);

        Child = grid;
    }
}

public class ProfileStatusConverter : Microsoft.UI.Xaml.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return value is true ? "Active Profile" : "Inactive";
    }
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
}