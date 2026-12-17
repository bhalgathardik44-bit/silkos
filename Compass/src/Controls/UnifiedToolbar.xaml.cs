using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Compass.ViewModels;
using Compass.Converters;

namespace Compass.Controls;

public sealed partial class UnifiedToolbar : UserControl
{
    public ToolbarViewModel ViewModel { get; set; } = null!;
    public TabStripViewModel TabStripViewModel { get; set; } = null!;
    public SmartSearchViewModel SmartSearchViewModel { get; set; } = null!;

    public UnifiedToolbar()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is ToolbarViewModel vm)
        {
            ViewModel = vm;
        }
    }

    private void OnSmartSearchGotFocus(object sender, RoutedEventArgs e)
    {
        SmartSearchViewModel.IsFocused = true;
    }

    private void OnSmartSearchLostFocus(object sender, RoutedEventArgs e)
    {
        // Delay to allow suggestion clicks
        _ = Task.Delay(200).ContinueWith(_ =>
        {
            DispatcherQueue.TryEnqueue(() => SmartSearchViewModel.IsFocused = false);
        });
    }

    private void OnSmartSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        // Query binding handles this
    }

    private void OnSmartSearchKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            SmartSearchViewModel.SubmitQueryCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Windows.System.VirtualKey.Escape)
        {
            SmartSearchViewModel.IsFocused = false;
            SmartSearchBox.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
            e.Handled = true;
        }
        else if (e.Key == Windows.System.VirtualKey.Down && SmartSearchViewModel.ShowSuggestions)
        {
            // Focus suggestions list
            e.Handled = true;
        }
    }

    private void OnSuggestionItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is SmartSearchViewModel.SearchSuggestion suggestion)
        {
            suggestion.Action?.Invoke();
            SmartSearchViewModel.ShowSuggestions = false;
            SmartSearchViewModel.IsFocused = false;
        }
    }

    private void OnOverflowClick(object sender, RoutedEventArgs e)
    {
        var menu = new MenuFlyout();
        
        // Add menu items
        var items = new[]
        {
            ("New Window", "\uE710", null),
            ("New Private Window", "\uE727", null),
            ("History", "\uE81C", null),
            ("Bookmarks", "\uE8A4", null),
            ("Reading List", "\uE70C", null),
            ("Downloads", "\uE896", null),
            ("Print", "\uE748", null),
            ("Find", "\uE721", null),
            ("Settings", "\uE713", null),
        };

        foreach (var (text, icon, shortcut) in items)
        {
            var item = new MenuFlyoutItem
            {
                Text = text,
                Icon = new FontIcon { Glyph = icon, FontSize = 16 }
            };
            menu.Items.Add(item);
        }

        menu.ShowAt(OverflowButton);
    }
}

// Additional converters needed
namespace Compass.Converters
{
    public class ReloadStopIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? "\uE72C" : "\uE72C"; // Reload/Stop - same icon, different state
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class ReloadStopTooltipConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? "Stop (Esc)" : "Reload (Ctrl+R)";
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class SuggestionTypeToStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value?.ToString() ?? string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class IntToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is int i && i > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
}