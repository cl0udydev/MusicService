using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using Avalonia.Styling;
using MusicService.ViewModels;

namespace MusicService.Views;

public partial class MainWindow : Window
{
    private bool _allowClose;
    private bool _closeAnimationStarted;
    private bool _minimizeAnimationStarted;
    private MainViewModel? _viewModel;
    private int _playerTransitionVersion;
    private int _contentTransitionVersion;

    private const double MinimumWindowWidth = 1350;
    private const double MinimumWindowHeight = 850;

    public MainWindow()
    {
        InitializeComponent();

        ApplyApplicationAccentColor();

        // Apply the minimums in code as well as XAML so the native resize limits
        // are configured before the window is first shown.
        MinWidth = MinimumWindowWidth;
        MinHeight = MinimumWindowHeight;
        CanResize = true;
        CanMaximize = true;
        Width = Math.Max(Width, MinWidth);
        Height = Math.Max(Height, MinHeight);
        DataContextChanged += (_, _) => AttachViewModel();
        Opened += async (_, _) => await AnimateWindowInAsync();
        Closing += OnWindowClosing;
        Closed += (_, _) =>
        {
            if (_viewModel != null)
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            (DataContext as IDisposable)?.Dispose();
        };

        // The first frame is transparent; the window fades into view after it is shown.
        Opacity = 0;
        ExpandedPlayerPanel.Opacity = 0;
    }

    private static void ApplyApplicationAccentColor()
    {
        const string accentHex = "#8B8FF5";
        var application = Application.Current;
        if (application == null)
            return;

        // Fluent controls (including native-looking selection and slider states)
        // use the application palette's accent color. Keep every theme variant
        // on the same MusicService accent instead of inheriting the Windows color.
        foreach (var fluentTheme in application.Styles.OfType<FluentTheme>())
        {
            foreach (var palette in fluentTheme.Palettes.Values)
                palette.Accent = Color.Parse(accentHex);
        }
    }

    private void AttachViewModel()
    {
        if (_viewModel != null)
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        _viewModel = DataContext as MainViewModel;
        if (_viewModel == null)
            return;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        if (_viewModel.IsPlayerExpanded)
            _ = AnimatePlayerPanelAsync(expand: true);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsPlayerExpanded) && _viewModel != null)
            _ = AnimatePlayerPanelAsync(_viewModel.IsPlayerExpanded);

        if (e.PropertyName == nameof(MainViewModel.CurrentListTitle))
            _ = AnimateContentTransitionAsync();
    }

    private async Task AnimateWindowInAsync()
    {
        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(360),
            Easing = new CubicEaseOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0d),
                    Setters = { new Setter(Visual.OpacityProperty, 0d) }
                },
                new KeyFrame
                {
                    Cue = new Cue(1d),
                    Setters = { new Setter(Visual.OpacityProperty, 1d) }
                }
            }
        };

        await animation.RunAsync(this);
    }

    private async Task AnimateContentTransitionAsync()
    {
        int version = ++_contentTransitionVersion;
        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(230),
            Easing = new CubicEaseOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0d),
                    Setters =
                    {
                        new Setter(Visual.OpacityProperty, 0.35d),
                        new Setter(Control.MarginProperty, new Thickness(0, 10, 0, 0))
                    }
                },
                new KeyFrame
                {
                    Cue = new Cue(1d),
                    Setters =
                    {
                        new Setter(Visual.OpacityProperty, 1d),
                        new Setter(Control.MarginProperty, new Thickness(0))
                    }
                }
            }
        };

        await animation.RunAsync(ContentTransitionHost);
        if (version == _contentTransitionVersion)
        {
            ContentTransitionHost.Opacity = 1;
            ContentTransitionHost.Margin = new Thickness(0);
        }
    }

    private async Task AnimatePlayerPanelAsync(bool expand)
    {
        int version = ++_playerTransitionVersion;

        if (expand)
        {
            ExpandedPlayerPanel.IsVisible = true;
            ExpandedPlayerPanel.Opacity = 0;
            ExpandedPlayerPanel.Margin = new Thickness(0, 26, 0, 0);
        }

        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(expand ? 330 : 250),
            Easing = new CubicEaseOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0d),
                    Setters =
                    {
                        new Setter(Visual.OpacityProperty, expand ? 0d : 1d),
                        new Setter(Control.MarginProperty, expand
                            ? new Thickness(0, 26, 0, 0)
                            : new Thickness(0))
                    }
                },
                new KeyFrame
                {
                    Cue = new Cue(1d),
                    Setters =
                    {
                        new Setter(Visual.OpacityProperty, expand ? 1d : 0d),
                        new Setter(Control.MarginProperty, expand
                            ? new Thickness(0)
                            : new Thickness(0, 26, 0, 0))
                    }
                }
            }
        };

        await animation.RunAsync(ExpandedPlayerPanel);
        if (version != _playerTransitionVersion)
            return;

        if (expand)
        {
            ExpandedPlayerPanel.Opacity = 1;
            ExpandedPlayerPanel.Margin = new Thickness(0);
        }
        else
        {
            ExpandedPlayerPanel.IsVisible = false;
            ExpandedPlayerPanel.Opacity = 0;
            ExpandedPlayerPanel.Margin = new Thickness(0);
        }
    }

    private async void OnMinimizeClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;

        if (_minimizeAnimationStarted || _closeAnimationStarted)
            return;

        _minimizeAnimationStarted = true;
        try
        {
            await AnimateFadeOutAsync(180);
            WindowState = WindowState.Minimized;
            Opacity = 1;
        }
        finally
        {
            _minimizeAnimationStarted = false;
        }
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MainViewModel viewModel)
            return;

        if (viewModel.SearchTracksCommand.CanExecute(null))
            viewModel.SearchTracksCommand.Execute(null);

        e.Handled = true;
    }

    private void OnMaximizeClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;

        if (!CanMaximize)
            return;

        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        Close();
    }

    private async void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_allowClose)
            return;

        e.Cancel = true;
        if (_closeAnimationStarted)
            return;

        _closeAnimationStarted = true;
        try
        {
            await AnimateFadeOutAsync(240);
            _allowClose = true;
            Close();
        }
        catch
        {
            _allowClose = true;
            Close();
        }
    }

    private async Task AnimateFadeOutAsync(double durationMs)
    {
        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(durationMs),
            Easing = new CubicEaseIn(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0d),
                    Setters = { new Setter(Visual.OpacityProperty, 1d) }
                },
                new KeyFrame
                {
                    Cue = new Cue(1d),
                    Setters = { new Setter(Visual.OpacityProperty, 0d) }
                }
            }
        };

        await animation.RunAsync(this);
    }
}