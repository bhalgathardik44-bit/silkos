using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.Models;
using Compass.Services;

namespace Compass.Views.Pages;

public sealed partial class ReadingListPage : Page
{
    public ReadingListPage()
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
        // Filter reading list
    }

    private void OnFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        // Filter by read/unread
    }

    private void OnAddCurrentPageClick(object sender, RoutedEventArgs e)
    {
        var mainWindow = App.MainWindow;
        if (mainWindow?.DataContext is MainViewModel vm)
        {
            var tab = vm.TabManager.ActiveTab;
            if (tab != null)
            {
                vm.SidebarViewModel?.AddToReadingListCommand.Execute(null);
            }
        }
    }

    private void OnSaveAllOfflineClick(object sender, RoutedEventArgs e)
    {
        // Save all unread items offline
    }
}

public sealed class ReadingListItemControl : UserControl
{
    public ReadingListItemControl()
    {
        var border = new Border
        {
            Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SurfaceBrush"],
            BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Margin = new Thickness(4),
            Padding = new Thickness(16)
        };

        var grid = new Grid 
        { 
            ColumnDefinitions = new ColumnDefinitionCollection { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = GridLength.Star } }, 
            ColumnSpacing = 16,
            RowDefinitions = new RowDefinitionCollection { new RowDefinition { Height = GridLength.Auto }, new RowDefinition { Height = GridLength.Star }, new RowDefinition { Height = GridLength.Auto } },
            RowSpacing = 12
        };

        // Preview Image
        var imageGrid = new Grid { Width = 120, Height = 140, CornerRadius = new CornerRadius(8) };
        imageGrid.Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SurfaceVariantBrush"];
        var image = new Image { Width = 120, Height = 140, Stretch = Stretch.UniformToFill };
        image.SetBinding(Image.SourceProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("PreviewImage"), Converter = Application.Current.Resources["ByteArrayToImageSourceConverter"] as Microsoft.UI.Xaml.Data.IValueConverter, Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        var placeholder = new FontIcon { Glyph = "\uE70C", FontSize = 32, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"], HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        imageGrid.Children.Add(image);
        imageGrid.Children.Add(placeholder);
        Grid.SetColumn(imageGrid, 0);
        Grid.SetRowSpan(imageGrid, 3);
        grid.Children.Add(imageGrid);

        // Title & Meta
        var infoStack = new StackPanel { Spacing = 6, MinWidth = 0 };
        var title = new TextBlock { Style = (Style)Application.Current.Resources["BodyMediumTextStyle"], TextWrapping = TextWrapping.Wrap, MaxLines = 3, TextTrimming = TextTrimming.CharacterEllipsis };
        title.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("Title"), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        var metaStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        var time = new TextBlock { Style = (Style)Application.Current.Resources["CaptionTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"] };
        time.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("EstimatedReadingTimeMinutes"), StringFormat = "~{0} min read", Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        var date = new TextBlock { Style = (Style)Application.Current.Resources["CaptionTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"] };
        date.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("DateAdded"), StringFormat = "Added {0:MMM d, yyyy}", Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        metaStack.Children.Add(time);
        metaStack.Children.Add(date);
        infoStack.Children.Add(title);
        infoStack.Children.Add(metaStack);
        Grid.SetColumn(infoStack, 1);
        Grid.SetRow(infoStack, 0);
        grid.Children.Add(infoStack);

        // Excerpt
        var excerpt = new TextBlock { Style = (Style)Application.Current.Resources["BodySmallTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"], TextWrapping = TextWrapping.Wrap, MaxLines = 4, TextTrimming = TextTrimming.CharacterEllipsis };
        excerpt.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("Excerpt"), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        Grid.SetColumn(excerpt, 1);
        Grid.SetRow(excerpt, 1);
        grid.Children.Add(excerpt);

        // Actions
        var actionsStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        
        var readBtn = new Button { Style = (Style)Application.Current.Resources["SecondaryButtonStyle"], Padding = new Thickness(12, 6) };
        readBtn.SetBinding(Button.ContentProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("IsRead"), Converter = new ReadButtonContentConverter(), Mode = Microsoft.UI.Xaml.Data.BindingMode.OneWay });
        readBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is ReadingListItem item) { var svc = (App.Current as App)?.Services.GetService<IReadingListService>(); svc?.MarkAsReadAsync(item.Id, !item.IsRead); } };
        actionsStack.Children.Add(readBtn);

        var offlineBtn = new Button { Style = (Style)Application.Current.Resources["ToolbarButtonStyle"], Width = 36, Height = 36, Padding = new Thickness(0), ToolTipService.ToolTip = "Save Offline" };
        offlineBtn.Content = new FontIcon { Glyph = "\uE70E", FontSize = 14 };
        offlineBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is ReadingListItem item) { var svc = (App.Current as App)?.Services.GetService<IReadingListService>(); svc?.SaveOfflineCopyAsync(item.Id); } };
        actionsStack.Children.Add(offlineBtn);

        var openBtn = new Button { Style = (Style)Application.Current.Resources["ToolbarButtonStyle"], Width = 36, Height = 36, Padding = new Thickness(0), ToolTipService.ToolTip = "Open" };
        openBtn.Content = new FontIcon { Glyph = "\uE739", FontSize = 14 };
        openBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is ReadingListItem item) { var mainWindow = App.MainWindow; if (mainWindow?.DataContext is MainViewModel vm) { vm.TabManager.CreateTab(item.Url); } } };
        actionsStack.Children.Add(openBtn);

        var deleteBtn = new Button { Style = (Style)Application.Current.Resources["ToolbarButtonStyle"], Width = 36, Height = 36, Padding = new Thickness(0), ToolTipService.ToolTip = "Remove" };
        deleteBtn.Content = new FontIcon { Glyph = "\uE711", FontSize = 14 };
        deleteBtn.Click += (s, e) => { if (s is Button btn && btn.DataContext is ReadingListItem item) { var svc = (App.Current as App)?.Services.GetService<IReadingListService>(); svc?.DeleteReadingListItemAsync(item.Id); } };
        actionsStack.Children.Add(deleteBtn);

        Grid.SetColumn(actionsStack, 1);
        Grid.SetRow(actionsStack, 2);
        grid.Children.Add(actionsStack);

        border.Child = grid;
        Content = border;
    }
}

public class ReadButtonContentConverter : Microsoft.UI.Xaml.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return value is true ? "Mark Unread" : "Mark Read";
    }
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
}