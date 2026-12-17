using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Compass.Services;

namespace Compass.Controls;

public sealed partial class ToastContainer : UserControl
{
    public NotificationService ViewModel { get; set; } = null!;

    public ToastContainer()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is NotificationService vm)
        {
            ViewModel = vm;
        }
    }

    private void OnActionClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is NotificationService.ToastNotification toast)
        {
            toast.Action?.Invoke();
            ViewModel.DismissToast(toast.Id);
        }
    }

    private void OnDismissClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is NotificationService.ToastNotification toast)
        {
            ViewModel.DismissToast(toast.Id);
        }
    }
}