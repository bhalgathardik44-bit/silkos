using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.ViewModels;
using Compass.Models;

namespace Compass.Views.Pages;

public sealed partial class SettingsPage : Page
{
    public SettingsViewModel ViewModel { get; set; } = null!;

    public SettingsPage()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is SettingsViewModel vm)
        {
            ViewModel = vm;
        }
    }

    private void OnSectionSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SectionsList.SelectedItem is SettingsViewModel.SettingsSectionItem item)
        {
            ViewModel.ActiveSection = item.Section;
        }
    }

    private void OnClearDataClick(object sender, RoutedEventArgs e)
    {
        // Show confirmation dialog
        ViewModel.ClearHistoryCommand.Execute(null);
    }

    private void OnAddProfileClick(object sender, RoutedEventArgs e)
    {
        ViewModel.AddProfileCommand.Execute(null);
    }

    private void OnSwitchProfileClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SettingsViewModel.ProfileViewModel profileVm)
        {
            ViewModel.SwitchProfileCommand.Execute(profileVm);
        }
    }

    private void OnDeleteProfileClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SettingsViewModel.ProfileViewModel profileVm)
        {
            ViewModel.DeleteProfileCommand.Execute(profileVm);
        }
    }

    private void OnBrowseDownloadPathClick(object sender, RoutedEventArgs e)
    {
        // Show folder picker
    }

    private void OnSetDefaultBrowserClick(object sender, RoutedEventArgs e)
    {
        ViewModel.SetAsDefaultBrowserCommand.Execute(null);
    }

    private void OnCheckUpdatesClick(object sender, RoutedEventArgs e)
    {
        ViewModel.CheckForUpdatesCommand.Execute(null);
    }
}

// Helper converters
namespace Compass.Converters
{
    public class SettingsSectionToItemConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is SettingsViewModel.SettingsSection section)
            {
                // This would need access to the Sections collection
                return null;
            }
            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            if (value is SettingsViewModel.SettingsSectionItem item)
            {
                return item.Section;
            }
            return SettingsViewModel.SettingsSection.General;
        }
    }

    public class EnumToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is Enum current && parameter is string target)
            {
                return current.ToString() == target ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToSwitchTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? "Switch Away" : "Switch To";
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }

    public class InverseBoolToVisConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is true ? Visibility.Collapsed : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return value is Visibility.Collapsed;
        }
    }
}