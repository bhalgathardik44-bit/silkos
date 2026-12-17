using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Compass.Core;
using Compass.Models;

namespace Compass.Services;

public sealed partial class NotificationService : ObservableObject, INotificationService
{
    private readonly ObservableCollection<ToastNotification> _toasts = new();
    private const int MaxToasts = 60;

    public IReadOnlyList<ToastNotification> Toasts => _toasts;

    public void ShowToast(ToastNotification toast)
    {
        if (_toasts.Count >= MaxToasts)
        {
            _toasts.RemoveAt(0);
        }
        _toasts.Add(toast);
        
        // Auto-dismiss after duration
        if (toast.Duration > TimeSpan.Zero)
        {
            _ = Task.Delay(toast.Duration).ContinueWith(_ => DismissToast(toast.Id));
        }
    }

    public void ShowUndoToast(string message, Action undoAction, TimeSpan? duration = null)
    {
        var toast = new ToastNotification
        {
            Id = Guid.NewGuid(),
            Title = "Action",
            Message = message,
            Type = ToastType.Undo,
            Duration = duration ?? TimeSpan.FromSeconds(5),
            Action = undoAction,
            ActionLabel = "Undo"
        };
        ShowToast(toast);
    }

    public void DismissToast(Guid id)
    {
        var toast = _toasts.FirstOrDefault(t => t.Id == id);
        if (toast != null)
        {
            _toasts.Remove(toast);
        }
    }

    public void ClearAllToasts()
    {
        _toasts.Clear();
    }
}

public partial class ToastNotification : ObservableObject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public ToastType Type { get; set; } = ToastType.Info;
    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(4);
    public string? Icon { get; set; }
    public string? ActionLabel { get; set; }
    public Action? Action { get; set; }
    public bool IsDismissible { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum ToastType
{
    Info,
    Success,
    Warning,
    Error,
    Undo,
    Download,
    Permission
}