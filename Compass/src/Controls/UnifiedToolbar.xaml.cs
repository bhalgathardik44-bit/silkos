using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Compass.ViewModels;
using Compass.Models;

namespace Compass.Controls;

public sealed partial class UnifiedToolbar : UserControl
{
    public ToolbarViewModel ViewModel { get; set; } = null!;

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
            ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ToolbarViewModel.ToolbarLayout))
        {
            UpdateLayoutState();
        }
        else if (e.PropertyName == nameof(ToolbarViewModel.ShowFavoritesBar))
        {
            UpdateFavoritesBarVisibility();
        }
    }

    public void Initialize(UnifiedToolbar toolbar)
    {
        UpdateLayoutState();
        UpdateFavoritesBarVisibility();
    }

    private void UpdateLayoutState()
    {
        var state = ViewModel.ToolbarLayout == ToolbarLayout.Separate ? "Separate" : "Unified";
        VisualStateManager.GoToState(this, state, true);
    }

    private void UpdateFavoritesBarVisibility()
    {
        FavoritesBar.Visibility = ViewModel.ShowFavoritesBar ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnUrlInputGotFocus(object sender, RoutedEventArgs e)
    {
        ViewModel.SmartSearchViewModel.FocusCommand.Execute(null);
    }

    private void OnUrlInputLostFocus(object sender, RoutedEventArgs e)
    {
        ViewModel.SmartSearchViewModel.BlurCommand.Execute(null);
    }

    private void OnUrlInputQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        if (args.ChosenSuggestion is SmartSearchViewModel.SearchSuggestion suggestion)
        {
            ViewModel.SmartSearchViewModel.SelectSuggestionCommand.Execute(suggestion);
        }
        else
        {
            ViewModel.SmartSearchViewModel.SubmitQueryCommand.Execute(null);
        }
    }

    private void OnUrlInputSuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        if (args.SelectedItem is SmartSearchViewModel.SearchSuggestion suggestion)
        {
            ViewModel.SmartSearchViewModel.SelectSuggestionCommand.Execute(suggestion);
        }
    }

    private void OnUrlInputTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
        {
            ViewModel.SmartSearchViewModel.Query = sender.Text;
        }
    }

    private void OnSearchInputGotFocus(object sender, RoutedEventArgs e)
    {
        ViewModel.SmartSearchViewModel.FocusCommand.Execute(null);
    }

    private void OnSearchInputLostFocus(object sender, RoutedEventArgs e)
    {
        ViewModel.SmartSearchViewModel.BlurCommand.Execute(null);
    }

    private void OnSearchInputQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        if (args.ChosenSuggestion is SmartSearchViewModel.SearchSuggestion suggestion)
        {
            ViewModel.SmartSearchViewModel.SelectSuggestionCommand.Execute(suggestion);
        }
        else
        {
            ViewModel.SmartSearchViewModel.SubmitQueryCommand.Execute(null);
        }
    }

    private void OnSearchInputSuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        if (args.SelectedItem is SmartSearchViewModel.SearchSuggestion suggestion)
        {
            ViewModel.SmartSearchViewModel.SelectSuggestionCommand.Execute(suggestion);
        }
    }

    private void OnSearchInputTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
        {
            ViewModel.SmartSearchViewModel.Query = sender.Text;
        }
    }

    private void OnFavoriteBarClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Bookmark bookmark)
        {
            ViewModel.TabManager.CreateTab(bookmark.Url);
        }
    }
}

// Converters for Toolbar
namespace Compass.Converters
{
    public class IsSearchEngineConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value is SmartSearchViewModel.SuggestionType.SearchEngine;
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotImplementedException();
    }
}