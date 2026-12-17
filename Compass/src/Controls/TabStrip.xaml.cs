using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Compass.ViewModels;
using Compass.Converters;

namespace Compass.Controls;

public sealed partial class TabStrip : UserControl
{
    public TabStripViewModel ViewModel { get; set; } = null!;
    private TabViewModel? _dragSourceTab;
    private int _dragOverIndex = -1;

    public TabStrip()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is TabStripViewModel vm)
        {
            ViewModel = vm;
        }
    }

    private void OnTabTapped(object sender, TappedRoutedEventArgs e)
    {
        if (sender is Border border && border.Tag is TabStripViewModel.TabViewModel tabVm)
        {
            ViewModel.ActivateTabCommand.Execute(tabVm);
        }
    }

    private void OnTabRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is Border border && border.Tag is TabStripViewModel.TabViewModel tabVm)
        {
            ShowTabContextMenu(tabVm, e.GetPosition(border));
        }
    }

    private void OnTabPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            if (border.FindName("CloseButton") is Button closeBtn)
            {
                closeBtn.Visibility = Visibility.Visible;
            }
        }
    }

    private void OnTabPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            if (border.FindName("CloseButton") is Button closeBtn)
            {
                closeBtn.Visibility = Visibility.Collapsed;
            }
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TabStripViewModel.TabViewModel tabVm)
        {
            ViewModel.CloseTabCommand.Execute(tabVm);
        }
    }

    private void OnTabDragOver(object sender, DragEventArgs e)
    {
        e.AcceptedOperation = DataPackageOperation.Move;
        e.DragUIOverride.Caption = "Move tab";
        e.DragUIOverride.IsGlyphVisible = false;

        if (sender is Border border && border.Tag is TabStripViewModel.TabViewModel targetTab)
        {
            var index = ViewModel.RegularTabs.IndexOf(targetTab);
            if (index >= 0)
            {
                _dragOverIndex = index;
                UpdateDropIndicator(index);
            }
        }
    }

    private void OnTabDrop(object sender, DragEventArgs e)
    {
        if (_dragSourceTab != null && _dragOverIndex >= 0)
        {
            var sourceIndex = ViewModel.Tabs.IndexOf(_dragSourceTab);
            if (sourceIndex != _dragOverIndex)
            {
                ViewModel.MoveTabCommand.Execute(new MoveTabArgs(_dragSourceTab, _dragOverIndex));
            }
        }
        ClearDropIndicator();
        _dragSourceTab = null;
        _dragOverIndex = -1;
    }

    private void OnTabDragLeave(object sender, DragEventArgs e)
    {
        // Keep indicator for now, clear on drop or drag end
    }

    private void UpdateDropIndicator(int index)
    {
        // Position drop indicator at tab boundary
        // This is simplified - real implementation would calculate exact position
        DropIndicator.Visibility = Visibility.Visible;
    }

    private void ClearDropIndicator()
    {
        DropIndicator.Visibility = Visibility.Collapsed;
    }

    private void ShowTabContextMenu(TabStripViewModel.TabViewModel tabVm, Point position)
    {
        var menu = new MenuFlyout();
        
        AddMenuItem(menu, "New Tab", "\uE710", () => ViewModel.NewTabCommand.Execute(null));
        AddMenuItem(menu, tabVm.Tab.IsPinned ? "Unpin Tab" : "Pin Tab", 
            tabVm.Tab.IsPinned ? "\uE719" : "\uE718", 
            () => ViewModel.PinTabCommand.Execute(tabVm));
        AddMenuItem(menu, "Duplicate Tab", "\uE8A4", () => ViewModel.DuplicateTabCommand.Execute(tabVm));
        AddMenuItem(menu, tabVm.Tab.IsMuted ? "Unmute Tab" : "Mute Tab", 
            tabVm.Tab.IsMuted ? "\uE7D2" : "\uE7D0", 
            () => ViewModel.MuteTabCommand.Execute(tabVm));
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Close Tab", "\uE711", () => ViewModel.CloseTabCommand.Execute(tabVm));
        AddMenuItem(menu, "Close Other Tabs", "\uE711", () => { /* TODO */ });
        AddMenuItem(menu, "Close Tabs to Right", "\uE711", () => { /* TODO */ });
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Reopen Closed Tab", "\uE7A6", () => ViewModel.ReopenClosedTabCommand.Execute(null));
        AddMenuItem(menu, "Move to New Window", "\uE70E", () => { /* TODO */ });
        
        menu.ShowAt(this, position);
    }

    private void AddMenuItem(MenuFlyout menu, string text, string icon, Action action)
    {
        var item = new MenuFlyoutItem
        {
            Text = text,
            Icon = new FontIcon { Glyph = icon, FontSize = 16 }
        };
        item.Click += (s, e) => action();
        menu.Items.Add(item);
    }
}

// Helper class for move tab command
public record MoveTabArgs(TabStripViewModel.TabViewModel Tab, int TargetIndex);

// Additional converters
namespace Compass.Converters
{
    public class TabBackgroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true 
                ? Application.Current.Resources["TabActiveBrush"] 
                : Application.Current.Resources["TabBackgroundBrush"];
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }

    public class TabForegroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true 
                ? Application.Current.Resources["OnSurfaceBrush"] 
                : Application.Current.Resources["OnSurfaceVariantBrush"];
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }
}