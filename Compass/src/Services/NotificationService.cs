using System.Collections.ObjectModel;
using Microsoft.Extensions.Logging;
using Compass.Core;

namespace Compass.Services;

public sealed class NotificationService : INotificationService
{
    private readonly ILogger<NotificationService> _logger;
    private readonly ObservableCollection<ToastNotification> _toasts = new();

    public event EventHandler? ToastsChanged;

    public IReadOnlyList<ToastNotification> Toasts => _toasts;

    public NotificationService(ILogger<NotificationService> logger)
    {
        _logger = logger;
    }

    public void ShowToast(ToastNotification toast)
    {
        toast.Id = Guid.NewGuid();
        toast.CreatedAt = DateTime.UtcNow;
        
        _toasts.Insert(0, toast);
        ToastsChanged?.Invoke(this, EventArgs.Empty);

        // Auto-dismiss after duration
        if (toast.Duration > TimeSpan.Zero)
        {
            _ = Task.Delay(toast.Duration).ContinueWith(_ => 
            {
                if (_toasts.Contains(toast))
                {
                    DismissToast(toast.Id);
                }
            });
        }

        // Limit to 10 toasts
        while (_toasts.Count > 10)
        {
            _toasts.RemoveAt(_toasts.Count - 1);
        }
    }

    public void ShowUndoToast(string message, Action undoAction, TimeSpan? duration = null)
    {
        var toast = new ToastNotification
        {
            Title = "Action Completed",
            Message = message,
            Type = ToastType.Info,
            Icon = "\uE7A6",
            ActionText = "Undo",
            Action = undoAction,
            Duration = duration ?? TimeSpan.FromSeconds(5)
        };
        ShowToast(toast);
    }

    public void DismissToast(Guid id)
    {
        var toast = _toasts.FirstOrDefault(t => t.Id == id);
        if (toast != null)
        {
            _toasts.Remove(toast);
            ToastsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void ClearAllToasts()
    {
        _toasts.Clear();
        ToastsChanged?.Invoke(this, EventArgs.Empty);
    }
}

public sealed class ToastNotification
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public ToastType Type { get; set; } = ToastType.Info;
    public string Icon { get; set; } = "\uE72E";
    public string? ActionText { get; set; }
    public Action? Action { get; set; }
    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(4);
    public DateTime CreatedAt { get; set; }
    public double Progress { get; set; }
    public bool ShowProgress { get; set; }
    public Microsoft.UI.Xaml.Media.Brush? IconBackground { get; set; }
    public Microsoft.UI.Xaml.Media.Brush? IconForeground { get; set; }

    public Microsoft.UI.Xaml.Media.Brush ResolvedIconBackground => Type switch
    {
        ToastType.Success => new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Green),
        ToastType.Error => new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Red),
        ToastType.Warning => new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Orange),
        _ => new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Blue)
    };

    public Microsoft.UI.Xaml.Media.Brush ResolvedIconForeground => new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.White);
}

public enum ToastType
{
    Info,
    Success,
    Warning,
    Error
}