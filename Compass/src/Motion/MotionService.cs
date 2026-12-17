using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
using Compass.Core;

namespace Compass.Motion;

public sealed partial class MotionService : ObservableObject, IMotionService
{
    private readonly ILogger<MotionService> _logger;
    private readonly DispatcherTimer _ticker;
    private readonly List<SpringAnimation> _activeSprings = new();
    private readonly object _lock = new();

    public MotionConfig Config { get; } = new();
    public bool IsReducedMotion { get; private set; }
    
    [ObservableProperty]
    public partial double GlobalSpeedMultiplier { get; set; } = 1.0;

    public event EventHandler? ReducedMotionChanged;

    public MotionService(ILogger<MotionService> logger)
    {
        _logger = logger;

        // Check system reduced motion setting
        IsReducedMotion = GetSystemReducedMotion();
        
        // Listen for system changes
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        // Animation ticker at 60fps
        _ticker = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16.67) };
        _ticker.Tick += OnTick;
        _ticker.Start();
    }

    private bool GetSystemReducedMotion()
    {
        try
        {
            // Check Windows "Show animations" setting
            var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop\WindowMetrics");
            // Actually use UI Settings
            var uiSettings = new Windows.UI.ViewManagement.UISettings();
            return !uiSettings.AnimationsEnabled;
        }
        catch
        {
            return false;
        }
    }

    private void OnUserPreferenceChanged(object sender, Windows.UI.ViewManagement.UserPreferenceChangedEventArgs e)
    {
        if (e.Kind == Windows.UI.ViewManagement.UserPreferenceKind.AnimationsEnabled)
        {
            var uiSettings = new Windows.UI.ViewManagement.UISettings();
            var newValue = !uiSettings.AnimationsEnabled;
            if (newValue != IsReducedMotion)
            {
                IsReducedMotion = newValue;
                ReducedMotionChanged?.Invoke(this, EventArgs.Empty);
                OnPropertyChanged(nameof(IsReducedMotion));
            }
        }
    }

    private void OnTick(object? sender, object e)
    {
        lock (_lock)
        {
            var now = DateTime.UtcNow;
            var completed = new List<SpringAnimation>();

            foreach (var spring in _activeSprings)
            {
                spring.Update(now);
                if (spring.IsComplete)
                {
                    completed.Add(spring);
                }
            }

            foreach (var spring in completed)
            {
                _activeSprings.Remove(spring);
                spring.OnComplete();
            }

            // Stop ticker if no active animations
            if (_activeSprings.Count == 0)
            {
                _ticker.Stop();
            }
        }
    }

    public SpringAnimation CreateSpring(SpringConfig config)
    {
        var spring = new SpringAnimation(config, this);
        lock (_lock)
        {
            _activeSprings.Add(spring);
            if (!_ticker.IsEnabled)
            {
                _ticker.Start();
            }
        }
        return spring;
    }

    public EasingAnimation CreateEasing(EasingConfig config)
    {
        return new EasingAnimation(config, this);
    }

    public FlipAnimation CreateFlip(FlipConfig config)
    {
        return new FlipAnimation(config, this);
    }

    public StaggeredAnimation CreateStagger(StaggerConfig config)
    {
        return new StaggeredAnimation(config, this);
    }

    public void StopAllAnimations()
    {
        lock (_lock)
        {
            foreach (var spring in _activeSprings)
            {
                spring.Cancel();
            }
            _activeSprings.Clear();
            _ticker.Stop();
        }
    }

    internal void RegisterSpring(SpringAnimation spring)
    {
        lock (_lock)
        {
            if (!_activeSprings.Contains(spring))
            {
                _activeSprings.Add(spring);
                if (!_ticker.IsEnabled)
                {
                    _ticker.Start();
                }
            }
        }
    }

    internal void UnregisterSpring(SpringAnimation spring)
    {
        lock (_lock)
        {
            _activeSprings.Remove(spring);
        }
    }
}

// Motion Config
public class MotionConfig
{
    // Durations (ms)
    public double ButtonPressDuration { get; set; } = 100;
    public double HoverDuration { get; set; } = 150;
    public double ToggleDuration { get; set; } = 220;
    public double MenuDuration { get; set; } = 260;
    public double ToastDuration { get; set; } = 280;
    public double CardMovementDuration { get; set; } = 320;
    public double ThemeWipeDuration { get; set; } = 600;

    // Spring defaults
    public SpringConfig DefaultSpring { get; set; } = new()
    {
        Stiffness = 170,
        Damping = 26,
        Mass = 1
    };

    public SpringConfig GentleSpring { get; set; } = new()
    {
        Stiffness = 120,
        Damping = 20,
        Mass = 1
    };

    public SpringConfig SnappySpring { get; set; } = new()
    {
        Stiffness = 280,
        Damping = 30,
        Mass = 1
    };

    // Gesture thresholds
    public double SwipeThreshold { get; set; } = 50;
    public double DragThreshold { get; set; } = 8;
    public double MaxRotationDegrees { get; set; } = 12;
    public double MagneticDistance { get; set; } = 40;

    // Reduced motion behavior
    public ReducedMotionBehavior ReducedMotionBehavior { get; set; } = ReducedMotionBehavior.FadeOnly;
}

public enum ReducedMotionBehavior
{
    FadeOnly,
    Instant,
    Minimal
}

// Animation Base
public abstract class Animation : IDisposable
{
    protected readonly MotionService _service;
    protected bool _isRunning;
    protected bool _isComplete;
    protected Action? _onComplete;
    protected Action? _onCancel;

    protected Animation(MotionService service)
    {
        _service = service;
    }

    public bool IsRunning => _isRunning;
    public bool IsComplete => _isComplete;

    public Animation OnComplete(Action action)
    {
        _onComplete = action;
        return this;
    }

    public Animation OnCancel(Action action)
    {
        _onCancel = action;
        return this;
    }

    public abstract void Start();
    public abstract void Cancel();
    public abstract void Dispose();

    protected void Complete()
    {
        _isRunning = false;
        _isComplete = true;
        _onComplete?.Invoke();
    }

    protected void CancelInternal()
    {
        _isRunning = false;
        _isComplete = true;
        _onCancel?.Invoke();
    }
}

// Spring Animation
public class SpringAnimation : Animation
{
    private readonly SpringConfig _config;
    private double _currentValue;
    private double _targetValue;
    private double _velocity;
    private DateTime _startTime;

    public double CurrentValue => _currentValue;
    public double TargetValue => _targetValue;
    public bool IsAtRest => Math.Abs(_velocity) < 0.01 && Math.Abs(_currentValue - _targetValue) < 0.01;

    public SpringAnimation(SpringConfig config, MotionService service) : base(service)
    {
        _config = config;
    }

    public SpringAnimation FromTo(double from, double to, SpringConfig? config = null, MotionService? service = null) 
        : base(service ?? throw new ArgumentNullException(nameof(service)))
    {
        _config = config ?? new SpringConfig();
        _currentValue = from;
        _targetValue = to;
    }

    public void SetTarget(double target)
    {
        _targetValue = target * _service.GlobalSpeedMultiplier;
    }

    public override void Start()
    {
        if (_isRunning) return;
        _isRunning = true;
        _startTime = DateTime.UtcNow;
        _service.RegisterSpring(this);
    }

    public override void Cancel()
    {
        CancelInternal();
        _service.UnregisterSpring(this);
    }

    public void Update(DateTime now)
    {
        if (!_isRunning || _isComplete) return;

        var dt = Math.Min((now - _startTime).TotalSeconds, 0.1); // Cap at 100ms
        _startTime = now;

        // Spring physics: F = -k * x - d * v
        var displacement = _currentValue - _targetValue;
        var springForce = -_config.Stiffness * displacement;
        var dampingForce = -_config.Damping * _velocity;
        var acceleration = (springForce + dampingForce) / _config.Mass;

        _velocity += acceleration * dt;
        _currentValue += _velocity * dt;

        // Check if settled
        if (IsAtRest)
        {
            _currentValue = _targetValue;
            _velocity = 0;
            Complete();
            _service.UnregisterSpring(this);
        }
    }

    public override void Dispose()
    {
        Cancel();
    }
}

public class SpringConfig
{
    public double Stiffness { get; set; } = 170;
    public double Damping { get; set; } = 26;
    public double Mass { get; set; } = 1;
}

// Easing Animation
public class EasingAnimation : Animation
{
    private readonly EasingConfig _config;
    private readonly Action<double> _updateAction;
    private DateTime _startTime;

    public EasingAnimation(EasingConfig config, MotionService service) : base(service)
    {
        _config = config;
    }

    public EasingAnimation(Action<double> updateAction, EasingConfig config, MotionService service) : base(service)
    {
        _updateAction = updateAction;
        _config = config;
    }

    public override void Start()
    {
        _isRunning = true;
        _startTime = DateTime.UtcNow;
        // Use Composition animations or Storyboard for actual UI updates
        // This is a simplified version
        var duration = _config.Duration * _service.GlobalSpeedMultiplier;
        var storyboard = new Storyboard();
        var animation = new DoubleAnimation
        {
            From = _config.From,
            To = _config.To,
            Duration = TimeSpan.FromMilliseconds(duration),
            EasingFunction = _config.EasingFunction ?? new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTargetProperty(animation, _config.TargetProperty);
        storyboard.Children.Add(animation);
        storyboard.Completed += (s, e) => Complete();
        storyboard.Begin();
    }

    public override void Cancel()
    {
        CancelInternal();
    }

    public override void Dispose() { }
}

public class EasingConfig
{
    public double From { get; set; }
    public double To { get; set; }
    public double Duration { get; set; } = 300;
    public EasingFunctionBase? EasingFunction { get; set; }
    public string TargetProperty { get; set; } = "Opacity";
}

// FLIP Animation
public class FlipAnimation : Animation
{
    private readonly FlipConfig _config;
    private Rect _firstRect;
    private Rect _lastRect;

    public FlipAnimation(FlipConfig config, MotionService service) : base(service)
    {
        _config = config;
    }

    public override void Start()
    {
        _isRunning = true;
        _firstRect = _config.Element.TransformToVisual(null).TransformBounds(new Rect(0, 0, _config.Element.ActualWidth, _config.Element.ActualHeight));
        
        // Force layout update
        _config.Element.UpdateLayout();
        
        _lastRect = _config.Element.TransformToVisual(null).TransformBounds(new Rect(0, 0, _config.Element.ActualWidth, _config.Element.ActualHeight));
        
        // Calculate delta
        var dx = _firstRect.X - _lastRect.X;
        var dy = _firstRect.Y - _lastRect.Y;
        var sx = _firstRect.Width / _lastRect.Width;
        var sy = _firstRect.Height / _lastRect.Height;

        // Apply inverse transform
        var transform = new CompositeTransform
        {
            TranslateX = dx,
            TranslateY = dy,
            ScaleX = sx,
            ScaleY = sy
        };
        _config.Element.RenderTransform = transform;

        // Animate to identity
        var duration = _config.Duration * _service.GlobalSpeedMultiplier;
        var storyboard = new Storyboard();
        
        var txAnim = new DoubleAnimation { From = dx, To = 0, Duration = TimeSpan.FromMilliseconds(duration), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        var tyAnim = new DoubleAnimation { From = dy, To = 0, Duration = TimeSpan.FromMilliseconds(duration), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        var sxAnim = new DoubleAnimation { From = sx, To = 1, Duration = TimeSpan.FromMilliseconds(duration), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        var syAnim = new DoubleAnimation { From = sy, To = 1, Duration = TimeSpan.FromMilliseconds(duration), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };

        Storyboard.SetTarget(txAnim, transform);
        Storyboard.SetTargetProperty(txAnim, "TranslateX");
        Storyboard.SetTarget(tyAnim, transform);
        Storyboard.SetTargetProperty(tyAnim, "TranslateY");
        Storyboard.SetTarget(sxAnim, transform);
        Storyboard.SetTargetProperty(sxAnim, "ScaleX");
        Storyboard.SetTarget(syAnim, transform);
        Storyboard.SetTargetProperty(syAnim, "ScaleY");

        storyboard.Children.Add(txAnim);
        storyboard.Children.Add(tyAnim);
        storyboard.Children.Add(sxAnim);
        storyboard.Children.Add(syAnim);

        storyboard.Completed += (s, e) => 
        {
            _config.Element.RenderTransform = null;
            Complete();
        };
        
        storyboard.Begin();
    }

    public override void Cancel()
    {
        _config.Element.RenderTransform = null;
        CancelInternal();
    }

    public override void Dispose() { }
}

public class FlipConfig
{
    public FrameworkElement Element { get; set; } = null!;
    public double Duration { get; set; } = 300;
}

// Staggered Animation
public class StaggeredAnimation : Animation
{
    private readonly StaggerConfig _config;
    private int _currentIndex = 0;

    public StaggeredAnimation(StaggerConfig config, MotionService service) : base(service)
    {
        _config = config;
    }

    public override void Start()
    {
        _isRunning = true;
        _currentIndex = 0;
        RunNext();
    }

    private void RunNext()
    {
        if (_currentIndex >= _config.Items.Count)
        {
            Complete();
            return;
        }

        var item = _config.Items[_currentIndex];
        var delay = _currentIndex * _config.StaggerDelay;
        
        Task.Delay(TimeSpan.FromMilliseconds(delay * _service.GlobalSpeedMultiplier))
            .ContinueWith(_ => 
            {
                if (!_isRunning) return;
                
                item.Action?.Invoke();
                _currentIndex++;
                RunNext();
            });
    }

    public override void Cancel()
    {
        _isRunning = false;
        CancelInternal();
    }

    public override void Dispose() { }
}

public class StaggerConfig
{
    public List<StaggerItem> Items { get; set; } = new();
    public double StaggerDelay { get; set; } = 50;
}

public class StaggerItem
{
    public Action? Action { get; set; }
    public FrameworkElement? Element { get; set; }
}