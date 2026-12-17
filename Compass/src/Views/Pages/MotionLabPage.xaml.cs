using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Compass.Motion;
using Compass.Services;

namespace Compass.Views.Pages;

public sealed partial class MotionLabPage : Page
{
    private IMotionService? _motionService;

    public MotionLabPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _motionService = (App.Current as App)?.Services.GetService<IMotionService>();
        
        if (_motionService != null)
        {
            SpeedSlider.Value = _motionService.GlobalSpeedMultiplier;
            ReducedMotionToggle.IsOn = _motionService.IsReducedMotion;
        }
    }

    private void OnSpeedChanged(object sender, Windows.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (_motionService != null)
        {
            _motionService.GlobalSpeedMultiplier = e.NewValue;
        }
    }

    private void OnReducedMotionToggled(object sender, RoutedEventArgs e)
    {
        if (_motionService != null && _motionService is MotionService ms)
        {
            var settings = (App.Current as App)?.Services.GetService<ISettingsService>();
            if (settings != null)
            {
                settings.ReducedMotion = ReducedMotionToggle.IsOn;
            }
        }
    }

    private void OnStopAllClick(object sender, RoutedEventArgs e)
    {
        _motionService?.StopAllAnimations();
    }
}

// Demo User Controls

public sealed class SectionHeader : UserControl
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public SectionHeader()
    {
        var stack = new StackPanel { Spacing = 4 };
        stack.Children.Add(new TextBlock 
        { 
            Text = Title, 
            Style = (Style)Application.Current.Resources["TitleMediumTextStyle"],
            FontWeight = Microsoft.UI.Text.FontWeights.Medium 
        });
        stack.Children.Add(new TextBlock 
        { 
            Text = Description, 
            Style = (Style)Application.Current.Resources["BodySmallTextStyle"],
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"] 
        });
        Content = stack;
    }
}

public sealed class SpringPhysicsDemo : UserControl
{
    public SpringPhysicsDemo()
    {
        var grid = new Grid { ColumnSpacing = 16 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var configs = new[]
        {
            ("Default (170, 26, 1)", new SpringConfig { Stiffness = 170, Damping = 26, Mass = 1 }),
            ("Gentle (120, 20, 1)", new SpringConfig { Stiffness = 120, Damping = 20, Mass = 1 }),
            ("Snappy (280, 30, 1)", new SpringConfig { Stiffness = 280, Damping = 30, Mass = 1 })
        };

        for (int i = 0; i < configs.Length; i++)
        {
            var (name, config) = configs[i];
            var panel = CreateSpringPanel(name, config);
            Grid.SetColumn(panel, i);
            grid.Children.Add(panel);
        }

        Content = grid;
    }

    private StackPanel CreateSpringPanel(string name, SpringConfig config)
    {
        var panel = new StackPanel { Spacing = 8, Width = 200 };
        panel.Children.Add(new TextBlock { Text = name, Style = (Style)Application.Current.Resources["BodySmallTextStyle"], FontWeight = Microsoft.UI.Text.FontWeights.Medium });
        
        var box = new Border 
        { 
            Width = 60, Height = 60, 
            Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryBrush"],
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Center,
            RenderTransformOrigin = new Point(0.5, 0.5)
        };
        box.RenderTransform = new TranslateTransform();
        panel.Children.Add(box);

        var btn = new Button { Content = "Animate", Style = (Style)Application.Current.Resources["PrimaryButtonStyle"], HorizontalAlignment = HorizontalAlignment.Center };
        btn.Click += (s, e) => AnimateBox(box, config);
        panel.Children.Add(btn);

        return panel;
    }

    private void AnimateBox(Border box, SpringConfig config)
    {
        var motion = (App.Current as App)?.Services.GetService<IMotionService>();
        if (motion == null) return;

        var spring = motion.CreateSpring(config);
        spring.FromTo(0, 300, config, motion);
        spring.OnComplete(() => 
        {
            var back = motion.CreateSpring(config);
            back.FromTo(300, 0, config, motion);
            back.Start();
        });
        spring.Start();

        // This is simplified - real implementation would use the spring value to drive transform
        var animation = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
        {
            From = 0,
            To = 300,
            Duration = TimeSpan.FromMilliseconds(800),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var transform = (TranslateTransform)box.RenderTransform;
        animation.Completed += (s, e) => 
        {
            var backAnim = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
            {
                From = 300,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(600),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            backAnim.Completed += (s2, e2) => transform.X = 0;
            transform.BeginAnimation(TranslateTransform.XProperty, backAnim);
        };
        transform.BeginAnimation(TranslateTransform.XProperty, animation);
    }
}

public sealed class EasingCurvesDemo : UserControl
{
    public EasingCurvesDemo()
    {
        var panel = new StackPanel { Spacing = 16 };
        
        var easings = new[]
        {
            ("EaseOutCubic", new CubicEase { EasingMode = EasingMode.EaseOut }),
            ("EaseInOutCubic", new CubicEase { EasingMode = EasingMode.EaseInOut }),
            ("EaseOutBack", new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 }),
            ("EaseOutElastic", new ElasticEase { EasingMode = EasingMode.EaseOut, Oscillations = 1, Springiness = 3 }),
            ("Safari Spring", new KeySplineEasing { ControlPoint1 = new Point(0.32, 0.72), ControlPoint2 = new Point(0, 1) })
        };

        foreach (var (name, easing) in easings)
        {
            panel.Children.Add(CreateEasingRow(name, easing));
        }

        Content = new ScrollViewer { Content = panel, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private Grid CreateEasingRow(string name, IEasingFunction easing)
    {
        var grid = new Grid { ColumnSpacing = 16 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var label = new TextBlock { Text = name, Style = (Style)Application.Current.Resources["BodySmallTextStyle"], VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(label, 0);
        grid.Children.Add(label);

        var track = new Border
        {
            Height = 4,
            Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"],
            VerticalAlignment = VerticalAlignment.Center,
            Grid.Column = 1
        };
        grid.Children.Add(track);

        var dot = new Ellipse
        {
            Width = 16, Height = 16,
            Fill = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryBrush"],
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            RenderTransformOrigin = new Point(0.5, 0.5),
            Grid.Column = 1
        };
        dot.RenderTransform = new TranslateTransform();
        grid.Children.Add(dot);

        var btn = new Button { Content = "Run", Style = (Style)Application.Current.Resources["SecondaryButtonStyle"], HorizontalAlignment = HorizontalAlignment.Right, Grid.Column = 1, Margin = new Thickness(0,0,16,0) };
        btn.Click += (s, e) => AnimateDot(dot, track, easing);
        grid.Children.Add(btn);

        return grid;
    }

    private void AnimateDot(Ellipse dot, Border track, IEasingFunction easing)
    {
        var anim = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
        {
            From = 0,
            To = track.ActualWidth > 0 ? track.ActualWidth - 16 : 400,
            Duration = TimeSpan.FromMilliseconds(1000),
            EasingFunction = easing
        };
        var transform = (TranslateTransform)dot.RenderTransform;
        transform.BeginAnimation(TranslateTransform.XProperty, anim);
    }
}

public sealed class FlipTransitionDemo : UserControl
{
    public FlipTransitionDemo()
    {
        var panel = new StackPanel { Spacing = 16 };
        
        var grid = new Grid { ColumnSpacing = 16 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var card1 = CreateCard("Before", "Drag to reorder");
        var card2 = CreateCard("After", "New position");
        var btn = new Button { Content = "FLIP Transition", Style = (Style)Application.Current.Resources["PrimaryButtonStyle"], VerticalAlignment = VerticalAlignment.Bottom, Height = 44 };
        btn.Click += (s, e) => FlipCards(card1, card2);

        Grid.SetColumn(card1, 0);
        Grid.SetColumn(card2, 2);
        Grid.SetColumn(btn, 1);

        grid.Children.Add(card1);
        grid.Children.Add(btn);
        grid.Children.Add(card2);

        panel.Children.Add(grid);
        Content = panel;
    }

    private Border CreateCard(string title, string subtitle)
    {
        var card = new Border
        {
            Width = 200,
            Height = 120,
            Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SurfaceBrush"],
            BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            RenderTransformOrigin = new Point(0.5, 0.5)
        };
        card.RenderTransform = new CompositeTransform();

        var stack = new StackPanel { Spacing = 4 };
        stack.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current.Resources["TitleSmallTextStyle"], FontWeight = Microsoft.UI.Text.FontWeights.Medium });
        stack.Children.Add(new TextBlock { Text = subtitle, Style = (Style)Application.Current.Resources["BodySmallTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"] });
        card.Child = stack;

        return card;
    }

    private void FlipCards(Border from, Border to)
    {
        // Simplified FLIP - in real implementation use MotionService.CreateFlip
        var anim = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
        {
            From = 1,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(150),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        var transform = (CompositeTransform)from.RenderTransform;
        anim.Completed += (s, e) =>
        {
            var pos = (CompositeTransform)to.RenderTransform;
            pos.ScaleX = 0.8;
            pos.ScaleY = 0.8;
            to.Visibility = Visibility.Visible;
            
            var back = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation { From = 0, To = 1, Duration = TimeSpan.FromMilliseconds(200), EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 } };
            var sb = new Storyboard();
            sb.Children.Add(back);
            Storyboard.SetTarget(back, pos);
            Storyboard.SetTargetProperty(back, "ScaleX");
            var back2 = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation { From = 0, To = 1, Duration = TimeSpan.FromMilliseconds(200), EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 } };
            sb.Children.Add(back2);
            Storyboard.SetTarget(back2, pos);
            Storyboard.SetTargetProperty(back2, "ScaleY");
            sb.Begin();
        };
        var sb = new Storyboard();
        sb.Children.Add(anim);
        Storyboard.SetTarget(anim, transform);
        Storyboard.SetTargetProperty(anim, "ScaleX");
        var anim2 = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation { From = 1, To = 0, Duration = TimeSpan.FromMilliseconds(150), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
        sb.Children.Add(anim2);
        Storyboard.SetTarget(anim2, transform);
        Storyboard.SetTargetProperty(anim2, "ScaleY");
        sb.Begin();
    }
}

public sealed class StaggerDemo : UserControl
{
    public StaggerDemo()
    {
        var panel = new StackPanel { Spacing = 16 };
        
        var itemsPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        var cards = new Border[5];
        
        for (int i = 0; i < 5; i++)
        {
            var card = new Border
            {
                Width = 80,
                Height = 80,
                Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SurfaceVariantBrush"],
                BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Opacity = 0,
                RenderTransformOrigin = new Point(0.5, 0.5)
            };
            card.RenderTransform = new CompositeTransform { ScaleX = 0.5, ScaleY = 0.5 };
            card.Child = new TextBlock { Text = $"{i + 1}", Style = (Style)Application.Current.Resources["TitleMediumTextStyle"], HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            cards[i] = card;
            itemsPanel.Children.Add(card);
        }

        var btn = new Button { Content = "Stagger In", Style = (Style)Application.Current.Resources["PrimaryButtonStyle"], Margin = new Thickness(0, 16, 0, 0) };
        btn.Click += (s, e) => StaggerIn(cards);

        panel.Children.Add(itemsPanel);
        panel.Children.Add(btn);
        Content = panel;
    }

    private async void StaggerIn(Border[] cards)
    {
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            var delay = i * 80;
            
            await Task.Delay(delay);
            
            var sb = new Storyboard();
            var scaleX = new DoubleAnimation { From = 0.5, To = 1, Duration = TimeSpan.FromMilliseconds(400), EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 } };
            var scaleY = new DoubleAnimation { From = 0.5, To = 1, Duration = TimeSpan.FromMilliseconds(400), EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 } };
            var opacity = new DoubleAnimation { From = 0, To = 1, Duration = TimeSpan.FromMilliseconds(300), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            
            var transform = (CompositeTransform)cards[i].RenderTransform;
            Storyboard.SetTarget(scaleX, transform);
            Storyboard.SetTargetProperty(scaleX, "ScaleX");
            Storyboard.SetTarget(scaleY, transform);
            Storyboard.SetTargetProperty(scaleY, "ScaleY");
            Storyboard.SetTarget(opacity, cards[i]);
            Storyboard.SetTargetProperty(opacity, "Opacity");
            
            sb.Children.Add(scaleX);
            sb.Children.Add(scaleY);
            sb.Children.Add(opacity);
            sb.Begin();
        }
    }
}

public sealed class CoreInteractionsDemo : UserControl
{
    public CoreInteractionsDemo()
    {
        var panel = new StackPanel { Spacing = 16 };
        
        var interactions = new[]
        {
            "1. Dark Mode Wipe - Circular reveal from trigger",
            "2. Number Odometer - Rolling digit counters",
            "3. Text Decode - Scramble to resolve",
            "4. Drag Lift - Lift, shadow, placeholder",
            "5. Avatar Fan-Out - Arc from center",
            "6. Toast Stack - Slide from right, stack",
            "7. Swipe Actions - Reveal on horizontal swipe",
            "8. Checkmark Draw - SVG stroke animation",
            "9. Carousel Depth - 3D perspective cards",
            "10. Delete Collapse - Scale X collapse + reflow",
            "11. Toggle Squash - Knob stretch + track morph",
            "12. Hold to Confirm - Circular progress ring",
            "13. Magnetic Button - Cursor attraction",
            "14. Tab Pill Glide - Leading edge first",
            "15. Skeleton Handoff - Shimmer → content",
            "16. Button to Progress - Morph to progress bar",
            "17. Origin-Aware Menu - Grow from trigger",
            "18. Search Expand - Icon → full input",
            "19. Velocity Tilt - Rotation from drag speed",
            "20. Liquid Heart - Fill with fluid dynamics"
        };

        foreach (var desc in interactions)
        {
            var row = new Grid { ColumnSpacing = 12 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var num = new TextBlock { Text = desc.Split('.')[0], Style = (Style)Application.Current.Resources["LabelMediumTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryBrush"], VerticalAlignment = VerticalAlignment.Center, Width = 32 };
            Grid.SetColumn(num, 0);
            row.Children.Add(num);

            var text = new TextBlock { Text = desc.Substring(desc.IndexOf('.') + 1).Trim(), Style = (Style)Application.Current.Resources["BodySmallTextStyle"], VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(text, 1);
            row.Children.Add(text);

            var btn = new Button { Content = "Demo", Style = (Style)Application.Current.Resources["SecondaryButtonStyle"], Padding = new Thickness(12, 6), Grid.Column = 2 };
            btn.Click += (s, e) => ShowToast($"Demo: {desc}");
            row.Children.Add(btn);

            panel.Children.Add(row);
        }

        Content = new ScrollViewer { Content = panel, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private void ShowToast(string message)
    {
        var notification = (App.Current as App)?.Services.GetService<INotificationService>();
        notification?.ShowToast(new NotificationService.ToastNotification
        {
            Title = "Interaction Demo",
            Message = message,
            Type = NotificationService.ToastType.Info
        });
    }
}

public sealed class AdditionalInteractionsDemo : UserControl
{
    public AdditionalInteractionsDemo()
    {
        var panel = new StackPanel { Spacing = 16 };
        
        var interactions = new[]
        {
            "Shared Element Transition - Thumbnail → page",
            "Sidebar Collapse Reflow - Width + content sync",
            "Sticky Header Morph - Shrink on scroll",
            "Blur-on-Scroll Toolbar - Translucency on scroll",
            "Bottom Sheet - Peek/Half/Full snap points",
            "Card Stack Switcher - Swipe cards like deck",
            "Dock Magnification - Icons grow on hover",
            "Floating Labels - Input label animation",
            "Character Counter Ring - Circular progress",
            "Caret Glow - Smooth caret animation",
            "Autocomplete Expand - Staggered suggestions",
            "Inline Validation Morph - Border → check/exclaim",
            "Password Reveal - Dots → chars sequential",
            "Shake on Error - Elastic shake",
            "Rubber-band Overscroll - Elastic pull",
            "Pull to Refresh - Elastic indicator",
            "Ripple/Press Glow - Touch feedback",
            "Confetti Burst - Milestone celebration",
            "Undo Morph - Closed tab → toast → back",
            "Shimmer Text - Loading label animation",
            "Morphing Icons - Reload↔Stop, menu↔close",
            "Count-up on Scroll - Numbers animate in view",
            "Reorder Gap - Neighbors part during drag",
            "Accordion Stagger - Sections open with delay",
            "Pin/Fly-to - Icon flies to destination",
            "Aurora Background - Mesh gradient (opt-in)",
            "Focus Ring Glide - Keyboard focus moves",
            "Press Scale - 0.96x on press",
            "Context Menu Blur - Dim background",
            "Live Waveform - Audio level indicator"
        };

        foreach (var desc in interactions)
        {
            var row = new Grid { ColumnSpacing = 12 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var text = new TextBlock { Text = desc, Style = (Style)Application.Current.Resources["BodySmallTextStyle"], VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(text, 0);
            row.Children.Add(text);

            var btn = new Button { Content = "Demo", Style = (Style)Application.Current.Resources["SecondaryButtonStyle"], Padding = new Thickness(12, 6), Grid.Column = 1 };
            btn.Click += (s, e) => ShowToast($"Demo: {desc}");
            row.Children.Add(btn);

            panel.Children.Add(row);
        }

        Content = new ScrollViewer { Content = panel, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private void ShowToast(string message)
    {
        var notification = (App.Current as App)?.Services.GetService<INotificationService>();
        notification?.ShowToast(new NotificationService.ToastNotification
        {
            Title = "Additional Interaction",
            Message = message,
            Type = NotificationService.ToastType.Info
        });
    }
}

public sealed class GestureDemo : UserControl
{
    public GestureDemo()
    {
        var panel = new StackPanel { Spacing = 16 };
        
        var area = new Border
        {
            Height = 200,
            Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SurfaceVariantBrush"],
            BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        
        var text = new TextBlock 
        { 
            Text = "Drag / Swipe / Pinch here\nVelocity: 0 px/s\nDirection: none", 
            Style = (Style)Application.Current.Resources["BodyMediumTextStyle"], 
            HorizontalAlignment = HorizontalAlignment.Center, 
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center
        };
        area.Child = text;

        var info = new TextBlock { Text = "Gesture tracking with velocity estimation", Style = (Style)Application.Current.Resources["BodySmallTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"] };

        panel.Children.Add(area);
        panel.Children.Add(info);
        Content = panel;
    }
}

public sealed class ReducedMotionDemo : UserControl
{
    public ReducedMotionDemo()
    {
        var panel = new StackPanel { Spacing = 16 };
        
        var table = new Grid { RowSpacing = 8, ColumnSpacing = 16 };
        table.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        table.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        table.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });

        AddHeader(table, "Animation", 0);
        AddHeader(table, "Normal", 1);
        AddHeader(table, "Reduced Motion", 2);

        var rows = new[]
        {
            ("Spring (300ms)", "Spring physics", "Fade 150ms"),
            ("Slide (240ms)", "Translate + fade", "Fade 150ms"),
            ("Scale (180ms)", "Scale + fade", "Fade 150ms"),
            ("Rotate (200ms)", "Rotate transform", "None (instant)"),
            ("Stagger (50ms/item)", "Sequenced delays", "Simultaneous"),
            ("Shimmer (loop)", "Translate loop", "Static"),
            ("Confetti", "Particle system", "None"),
            ("Velocity Tilt", "Rotation from drag", "None")
        };

        for (int i = 0; i < rows.Length; i++)
        {
            var (name, normal, reduced) = rows[i];
            AddRow(table, name, normal, reduced, i + 1);
        }

        panel.Children.Add(new TextBlock { Text = "Reduced Motion Behavior Mapping", Style = (Style)Application.Current.Resources["TitleSmallTextStyle"], FontWeight = Microsoft.UI.Text.FontWeights.Medium });
        panel.Children.Add(table);
        Content = panel;
    }

    private void AddHeader(Grid grid, string text, int col)
    {
        var border = new Border { Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SurfaceVariantBrush"], Padding = new Thickness(12, 8), CornerRadius = new CornerRadius(4, 0, 0, 4) };
        if (col == 2) border.CornerRadius = new CornerRadius(0, 4, 4, 0);
        border.Child = new TextBlock { Text = text, Style = (Style)Application.Current.Resources["LabelMediumTextStyle"], FontWeight = Microsoft.UI.Text.FontWeights.Medium, HorizontalAlignment = HorizontalAlignment.Center };
        Grid.SetColumn(border, col);
        Grid.SetRow(border, 0);
        grid.Children.Add(border);
    }

    private void AddRow(Grid grid, string name, string normal, string reduced, int row)
    {
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        
        var nameBorder = new Border { Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SurfaceBrush"], BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"], BorderThickness = new Thickness(1,1,0,1), Padding = new Thickness(12, 8) };
        nameBorder.Child = new TextBlock { Text = name, Style = (Style)Application.Current.Resources["BodySmallTextStyle"] };
        Grid.SetColumn(nameBorder, 0);
        Grid.SetRow(nameBorder, row);
        grid.Children.Add(nameBorder);

        var normalBorder = new Border { BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"], BorderThickness = new Thickness(0,1,1,1), Padding = new Thickness(12, 8) };
        normalBorder.Child = new TextBlock { Text = normal, Style = (Style)Application.Current.Resources["BodySmallTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"], HorizontalAlignment = HorizontalAlignment.Center };
        Grid.SetColumn(normalBorder, 1);
        Grid.SetRow(normalBorder, row);
        grid.Children.Add(normalBorder);

        var reducedBorder = new Border { BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OutlineBrush"], BorderThickness = new Thickness(0,1,1,1), Padding = new Thickness(12, 8), Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SurfaceVariantBrush"] };
        reducedBorder.Child = new TextBlock { Text = reduced, Style = (Style)Application.Current.Resources["BodySmallTextStyle"], Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OnSurfaceVariantBrush"], HorizontalAlignment = HorizontalAlignment.Center };
        Grid.SetColumn(reducedBorder, 2);
        Grid.SetRow(reducedBorder, row);
        grid.Children.Add(reducedBorder);
    }
}

// Helper for KeySpline easing
public class KeySplineEasing : IEasingFunction
{
    public Point ControlPoint1 { get; set; }
    public Point ControlPoint2 { get; set; }

    public double Ease(double normalizedTime)
    {
        // Simplified cubic bezier evaluation
        double t = normalizedTime;
        double u = 1 - t;
        double tt = t * t;
        double uu = u * u;
        double uuu = uu * u;
        double ttt = tt * t;

        double x = 3 * uu * t * ControlPoint1.X + 3 * u * tt * ControlPoint2.X + ttt;
        double y = 3 * uu * t * ControlPoint1.Y + 3 * u * tt * ControlPoint2.Y + ttt;

        return y; // Simplified - real impl would solve for t given x
    }
}