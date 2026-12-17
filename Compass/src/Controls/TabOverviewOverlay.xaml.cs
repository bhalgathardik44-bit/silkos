using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Compass.ViewModels;
using Compass.Models;
using Compass.Converters;

namespace Compass.Controls;

public sealed partial class TabOverviewOverlay : UserControl
{
    public TabOverviewViewModel ViewModel { get; set; } = null!;

    public TabOverviewOverlay()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is TabOverviewViewModel vm)
        {
            ViewModel = vm;
        }
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        // Filter tabs based on search query
        // This would be implemented with a filtered view
    }

    private void OnSearchQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        // Handle search submission
    }

    private void OnNewTabClick(object sender, RoutedEventArgs e)
    {
        ViewModel.TabManager.CreateTab("compass:start");
        ViewModel.Close();
    }

    private void OnNewGroupClick(object sender, RoutedEventArgs e)
    {
        ViewModel.CreateNewGroupCommand.Execute(null);
    }

    private void OnToggleCollapseClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TabOverviewGroup group)
        {
            ViewModel.ToggleGroupCollapseCommand.Execute(group);
        }
    }

    private void OnNewTabInGroupClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TabOverviewGroup group)
        {
            ViewModel.NewTabInGroupCommand.Execute(group);
        }
    }

    private void OnCloseGroupClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TabOverviewGroup group)
        {
            ViewModel.CloseGroupCommand.Execute(group);
        }
    }

    private void OnActivateTabClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TabOverviewItem item)
        {
            ViewModel.ActivateTabCommand.Execute(item);
        }
    }

    private void OnPinTabClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TabOverviewItem item)
        {
            ViewModel.PinTabCommand.Execute(item);
        }
    }

    private void OnCloseTabClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TabOverviewItem item)
        {
            ViewModel.CloseTabCommand.Execute(item);
        }
    }

    private void OnReopenClosedTabClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is ClosedTabInfo closedTab)
        {
            ViewModel.TabManager.ActivateTab(closedTab.Tab);
            ViewModel.Close();
        }
    }

    private void OnClearRecentlyClosedClick(object sender, RoutedEventArgs e)
    {
        ViewModel.TabManager.ClearRecentlyClosedTabs();
    }
}

// Additional converters for TabOverview
namespace Compass.Converters
{
    public class CollapseTooltipConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? "Expand Group" : "Collapse Group";
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }

    public class CollapseIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? "\uE70E" : "\uE70D"; // Chevron down/up
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }

    public class PinTooltipConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? "Unpin Tab" : "Pin Tab";
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }

    public class PinIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? "\uE719" : "\uE718"; // Pin/unpin
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }
}