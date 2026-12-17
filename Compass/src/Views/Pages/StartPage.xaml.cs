using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.ViewModels;
using Compass.Models;

namespace Compass.Views.Pages;

public sealed partial class StartPage : Page
{
    private DispatcherTimer? _dateTimeTimer;

    public StartPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateDateTime();
        _dateTimeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _dateTimeTimer.Tick += (s, e) => UpdateDateTime();
        _dateTimeTimer.Start();

        // Focus search box
        SearchBox.Focus(FocusState.Programmatic);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _dateTimeTimer?.Stop();
    }

    private void UpdateDateTime()
    {
        DateTimeText.Text = DateTime.Now.ToString("dddd, MMMM d, yyyy  •  h:mm tt");
    }

    private void OnSearchQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        if (args.ChosenSuggestion is SmartSearchViewModel.SearchSuggestion suggestion)
        {
            suggestion.Action?.Invoke();
        }
        else if (!string.IsNullOrWhiteSpace(sender.Text))
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel vm)
            {
                vm.SmartSearchViewModel.Query = sender.Text;
                vm.SmartSearchViewModel.SubmitQueryCommand.Execute(null);
            }
        }
    }

    private void OnSuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        if (args.SelectedItem is SmartSearchViewModel.SearchSuggestion suggestion)
        {
            suggestion.Action?.Invoke();
        }
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
        {
            var mainWindow = App.MainWindow;
            if (mainWindow?.DataContext is MainViewModel vm)
            {
                vm.SmartSearchViewModel.Query = sender.Text;
            }
        }
    }
}

// Start Page Section Control
public sealed class StartPageSectionControl : UserControl
{
    public string Title { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public IEnumerable<StartPageItem> ItemsSource { get; set; } = Array.Empty<StartPageItem>();
    public bool ShowSubtitle { get; set; }

    public StartPageSectionControl()
    {
        var border = new Border
        {
            Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SurfaceBrush"],
            BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(20)
        };

        var stack = new StackPanel { Spacing = 16 };

        // Header
        var header = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = GridLength.Star } }, ColumnSpacing = 12 };
        var iconGrid = new Grid { Width = 40, Height = 40, CornerRadius = new CornerRadius(10) };
        iconGrid.Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryBrush"];
        var icon = new FontIcon { Glyph = Icon, FontSize = 18, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnPrimaryBrush"], HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        iconGrid.Children.Add(icon);
        Grid.SetColumn(iconGrid, 0);
        header.Children.Add(iconGrid);

        var titleBlock = new TextBlock { Text = Title, Style = (Style)Application.Current.Resources["TitleMediumTextStyle"], FontWeight = Microsoft.UI.Text.FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(titleBlock, 1);
        header.Children.Add(titleBlock);
        stack.Children.Add(header);

        // Items Grid
        var itemsPanel = new ItemsWrapGrid { Orientation = Orientation.Horizontal, MaximumRowsOrColumns = 4, ItemWidth = 180, ItemHeight = 100 };
        var itemsControl = new ItemsControl { ItemsPanel = new ItemsPanelTemplate { itemsPanel }, ItemTemplate = CreateItemTemplate() };
        itemsControl.SetBinding(ItemsControl.ItemsSourceProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("ItemsSource"), Source = this, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        stack.Children.Add(itemsControl);

        border.Child = stack;
        Content = border;
    }

    private DataTemplate CreateItemTemplate()
    {
        var template = new DataTemplate();
        var factory = new FrameworkElementFactory(typeof(Border));
        factory.SetValue(Border.BackgroundProperty, Application.Current.Resources["SurfaceVariantBrush"]);
        factory.SetValue(Border.BorderBrushProperty, Application.Current.Resources["OutlineBrush"]);
        factory.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        factory.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
        factory.SetValue(Border.PaddingProperty, new Thickness(12));
        factory.SetValue(Border.MarginProperty, new Thickness(4));
        factory.SetValue(Border.TagProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("."), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });

        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(Grid.RowDefinitionsProperty, new RowDefinitionCollection { new RowDefinition { Height = GridLength.Auto }, new RowDefinition { Height = GridLength.Star }, new RowDefinition { Height = GridLength.Auto } });
        grid.SetValue(Grid.RowSpacingProperty, 8);

        // Favicon
        var faviconGrid = new FrameworkElementFactory(typeof(Grid));
        faviconGrid.SetValue(Grid.WidthProperty, 32);
        faviconGrid.SetValue(Grid.HeightProperty, 32);
        faviconGrid.SetValue(Grid.VerticalAlignmentProperty, VerticalAlignment.Top);
        faviconGrid.SetValue(Grid.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        faviconGrid.SetValue(Grid.RowProperty, 0);
        var faviconImage = new FrameworkElementFactory(typeof(Image));
        faviconImage.SetValue(Image.WidthProperty, 32);
        faviconImage.SetValue(Image.HeightProperty, 32);
        faviconImage.SetValue(Image.StretchProperty, Stretch.Uniform);
        faviconImage.SetValue(Image.SourceProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("FaviconUrl"), Converter = Application.Current.Resources["ByteArrayToImageSourceConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        faviconImage.SetValue(Image.VisibilityProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("FaviconUrl"), Converter = Application.Current.Resources["BoolToVisConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        faviconGrid.AppendChild(faviconImage);
        var faviconIcon = new FrameworkElementFactory(typeof(FontIcon));
        faviconIcon.SetValue(FontIcon.GlyphProperty, "\uE739");
        faviconIcon.SetValue(FontIcon.FontSizeProperty, 20);
        faviconIcon.SetValue(FontIcon.ForegroundProperty, Application.Current.Resources["OnSurfaceVariantBrush"]);
        faviconIcon.SetValue(FontIcon.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        faviconIcon.SetValue(FontIcon.VerticalAlignmentProperty, VerticalAlignment.Center);
        faviconIcon.SetValue(FontIcon.VisibilityProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("FaviconUrl"), Converter = Application.Current.Resources["InverseBoolToVisConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        faviconGrid.AppendChild(faviconIcon);
        grid.AppendChild(faviconGrid);

        // Title
        var titleBlock = new FrameworkElementFactory(typeof(TextBlock));
        titleBlock.SetValue(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("Title"), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        titleBlock.SetValue(TextBlock.StyleProperty, Application.Current.Resources["BodySmallTextStyle"]);
        titleBlock.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
        titleBlock.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        titleBlock.SetValue(TextBlock.MaxLinesProperty, 2);
        titleBlock.SetValue(Grid.RowProperty, 1);
        titleBlock.SetValue(TextBlock.MarginProperty, new Thickness(0, 8, 0, 0));
        grid.AppendChild(titleBlock);

        // Subtitle
        var subtitleBlock = new FrameworkElementFactory(typeof(TextBlock));
        subtitleBlock.SetValue(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("Subtitle"), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        subtitleBlock.SetValue(TextBlock.StyleProperty, Application.Current.Resources["CaptionTextStyle"]);
        subtitleBlock.SetValue(TextBlock.ForegroundProperty, Application.Current.Resources["OnSurfaceVariantBrush"]);
        subtitleBlock.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
        subtitleBlock.SetValue(Grid.RowProperty, 2);
        subtitleBlock.SetValue(TextBlock.VisibilityProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("Subtitle"), Converter = Application.Current.Resources["BoolToVisConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        grid.AppendChild(subtitleBlock);

        factory.AppendChild(grid);
        template.VisualTree = factory;
        return template;
    }
}