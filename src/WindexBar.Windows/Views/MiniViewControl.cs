using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Automation;
using System.Runtime.InteropServices;
using WindexBar.Core.Presentation;
using WindexBar.Windows.UI;

namespace WindexBar.Windows.Views;

internal sealed class MiniViewControl : UserControl
{
    [StructLayout(LayoutKind.Sequential)]
    private struct ScreenPoint { public int X; public int Y; }
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out ScreenPoint point);
    private readonly DispatcherTimer _contextHoverTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private global::Windows.Foundation.Rect _contextHoverBounds;

    private void CloseContextPopup()
    {
        _contextHoverTimer.Stop();
        _contextPopup.IsOpen = false;
    }
    public GaugeBar CurrentGauge { get; } = HudViewControl.CreateGauge("mini-current");
    public GaugeBar WeeklyGauge { get; } = HudViewControl.CreateGauge("mini-weekly");
    private readonly TextBlock _currentLabel = new();
    private readonly TextBlock _currentPercent = new();
    private readonly TextBlock _weeklyLabel = new();
    private readonly TextBlock _weeklyPercent = new();
    private readonly StackPanel _currentSection;
    private readonly StackPanel _weeklySection;
    private readonly Popup _exitAction = new()
    {
        IsLightDismissEnabled = true,
        ShouldConstrainToRootBounds = false
    };
    private readonly ToggleButton _exitButton;
    private readonly Button _quitButton;
    private readonly StackPanel _actionButtons = new() { Spacing = 6 };
    public bool IsExitActionVisible => _exitAction.IsOpen;
    public event EventHandler? ExitRequested;
    public event EventHandler? QuitRequested;

    public void HideExitAction()
    {
        _exitAction.IsOpen = false;
        CloseContextPopup();
    }

    public void ToggleExitAction(string label, string quitLabel)
    {
        if (IsExitActionVisible)
        {
            HideExitAction();
            return;
        }
        AutomationProperties.SetName(_exitButton, label);
        AutomationProperties.SetName(_quitButton, quitLabel);
        _exitButton.IsChecked = true;
        _exitAction.XamlRoot = XamlRoot;
        _exitAction.HorizontalOffset = ActualWidth + 6;
        _exitAction.VerticalOffset = Math.Max(0, (ActualHeight - 46) / 2);
        _exitAction.IsOpen = true;
        _exitButton.Focus(FocusState.Programmatic);
    }
    private readonly TextBlock _modelText = new()
    {
        FontSize = 10,
        TextTrimming = TextTrimming.CharacterEllipsis,
        TextWrapping = TextWrapping.NoWrap,
        Foreground = FeatureViewHelpers.Brush(0xFF, 0xC9, 0xC4, 0xD2)
    };
    private readonly TextBlock _contextText = new()
    {
        FontSize = 10,
        TextTrimming = TextTrimming.CharacterEllipsis,
        TextWrapping = TextWrapping.NoWrap,
        Foreground = FeatureViewHelpers.Brush(0xFF, 0xAA, 0xA2, 0xB6)
    };
    private readonly TextBlock _contextDetailsText = new()
    {
        Foreground = FeatureViewHelpers.Brush(0xFF, 0, 0, 0),
        FontSize = 11,
        TextWrapping = TextWrapping.Wrap,
        MaxWidth = 260
    };
    private readonly Popup _contextPopup = new()
    {
        ShouldConstrainToRootBounds = false,
        IsHitTestVisible = false
    };
    private readonly TextBlock _resetText = new()
    {
        FontSize = 10,
        Foreground = FeatureViewHelpers.Brush(0xFF, 0xAA, 0xA2, 0xB6),
        VerticalAlignment = VerticalAlignment.Center
    };

    public double ClientHeight => _currentSection.Visibility == Visibility.Visible ? 112 : 72;

    public MiniViewControl()
    {
        RequestedTheme = ElementTheme.Dark;
        var contextCard = new Border
        {
            RequestedTheme = ElementTheme.Light,
            Background = FeatureViewHelpers.Brush(0xFF, 0xFF, 0xFF, 0xFF),
            BorderBrush = FeatureViewHelpers.Brush(0xFF, 0xDD, 0xDD, 0xDD),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(7, 4, 7, 4),
            CornerRadius = new CornerRadius(4),
            IsHitTestVisible = false,
            Child = _contextDetailsText
        };
        _contextPopup.Child = contextCard;
        _contextHoverTimer.Tick += (_, _) =>
        {
            if (!GetCursorPos(out var cursor) ||
                !_contextHoverBounds.Contains(new global::Windows.Foundation.Point(cursor.X, cursor.Y)))
                CloseContextPopup();
        };
        _contextText.PointerEntered += (_, args) =>
        {
            if (_contextPopup.IsOpen || XamlRoot is null || !IsLoaded || IsExitActionVisible) return;
            if (!GetCursorPos(out var cursor)) return;
            var local = args.GetCurrentPoint(_contextText).Position;
            var scale = XamlRoot.RasterizationScale;
            _contextHoverBounds = new global::Windows.Foundation.Rect(
                cursor.X - local.X * scale, cursor.Y - local.Y * scale,
                _contextText.ActualWidth * scale, _contextText.ActualHeight * scale);
            _contextPopup.XamlRoot = XamlRoot;
            contextCard.Measure(new global::Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            var position = TransformToVisual(null).TransformPoint(new global::Windows.Foundation.Point());
            _contextPopup.HorizontalOffset = position.X + (ActualWidth - contextCard.DesiredSize.Width) / 2;
            _contextPopup.VerticalOffset = position.Y - contextCard.DesiredSize.Height - 8;
            _contextPopup.IsOpen = true;
            _contextHoverTimer.Start();
        };
        // Native popups can synthesize PointerExited even while the cursor is still
        // over the percentage. Check screen coordinates instead of reopening in a loop.
        _contextText.PointerPressed += (_, _) => CloseContextPopup();
        Unloaded += (_, _) => CloseContextPopup();
        var bars = new StackPanel { Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        _currentSection = CreateSection(CurrentGauge, _currentLabel, _currentPercent);
        _weeklySection = CreateSection(WeeklyGauge, _weeklyLabel, _weeklyPercent);
        var sessionInfo = new Grid { ColumnSpacing = 6 };
        sessionInfo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        sessionInfo.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        sessionInfo.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        sessionInfo.Children.Add(_modelText);
        Grid.SetColumn(_resetText, 1);
        sessionInfo.Children.Add(_resetText);
        Grid.SetColumn(_contextText, 2);
        sessionInfo.Children.Add(_contextText);
        bars.Children.Add(sessionInfo);
        bars.Children.Add(_currentSection);
        bars.Children.Add(_weeklySection);
        var root = new Grid();
        root.Children.Add(new Border
        {
            Padding = new Thickness(12, 8, 12, 8),
            Background = FeatureViewHelpers.Brush(0xFF, 0x1F, 0x1C, 0x24),
            Child = bars
        });
        var indicator = new MiniModeIndicator(compact: true, green: true);
        _exitButton = indicator.Button;
        indicator.Children.Remove(_exitButton);
        _exitButton.RequestedTheme = ElementTheme.Dark;
        _exitButton.Click += (_, _) =>
        {
            HideExitAction();
            ExitRequested?.Invoke(this, EventArgs.Empty);
        };
        _quitButton = new Button
        {
            Width = 20, Height = 20, MinWidth = 20, MinHeight = 20,
            Padding = new Thickness(0), CornerRadius = new CornerRadius(10),
            Background = FeatureViewHelpers.Brush(0xFF, 0x2A, 0x25, 0x30),
            BorderBrush = FeatureViewHelpers.Brush(0xFF, 0x59, 0x4E, 0x62),
            RequestedTheme = ElementTheme.Dark,
            Content = new TextBlock
            {
                Text = "⏻", FontSize = 13,
                FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Segoe UI Symbol"),
                Foreground = FeatureViewHelpers.Brush(0xFF, 0xFF, 0x59, 0x64)
            }
        };
        _quitButton.Click += (_, _) =>
        {
            HideExitAction();
            QuitRequested?.Invoke(this, EventArgs.Empty);
        };
        _actionButtons.Children.Add(_exitButton);
        _actionButtons.Children.Add(_quitButton);
        _exitAction.Child = _actionButtons;
        _actionButtons.KeyDown += (_, args) =>
        {
            if (args.Key != global::Windows.System.VirtualKey.Escape) return;
            HideExitAction();
            args.Handled = true;
        };
        root.Children.Add(_exitAction);
        root.Children.Add(_contextPopup);
        Unloaded += (_, _) => HideExitAction();
        Content = root;
    }

    private static StackPanel CreateSection(GaugeBar gauge, TextBlock label, TextBlock percent)
    {
        var section = new StackPanel { Spacing = 4 };
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        label.FontSize = percent.FontSize = 11;
        label.Foreground = FeatureViewHelpers.Brush(0xFF, 0xC9, 0xC4, 0xD2);
        percent.Foreground = FeatureViewHelpers.Brush(0xFF, 0xED, 0xE7, 0xFF);
        percent.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
        header.Children.Add(label);
        Grid.SetColumn(percent, 1);
        header.Children.Add(percent);
        section.Children.Add(header);
        section.Children.Add(gauge.Track);
        return section;
    }

    public void Bind(HudDisplayModel model, string currentLabel, string weeklyLabel,
        string modelName, string contextSummary, string contextDetails)
    {
        _modelText.Text = modelName;
        _contextText.Text = contextSummary;
        if (_contextDetailsText.Text != contextDetails) _contextDetailsText.Text = contextDetails;
        var nextReset = new[] { model.Current, model.Weekly }
            .Where(window => window.IsVisible && window.ResetsAt.HasValue)
            .Select(window => window.ResetsAt!.Value)
            .OrderBy(time => time)
            .Cast<DateTimeOffset?>()
            .FirstOrDefault();
        _resetText.Visibility = nextReset.HasValue ? Visibility.Visible : Visibility.Collapsed;
        if (nextReset is { } reset)
        {
            var remaining = reset - DateTimeOffset.Now;
            var countdown = remaining.TotalDays >= 1 ? $"{remaining.TotalDays:0.#}d"
                : remaining.TotalHours >= 1 ? $"{Math.Ceiling(remaining.TotalHours):0}h"
                : $"{Math.Max(0, Math.Ceiling(remaining.TotalMinutes)):0}m";
            _resetText.Text = $"↻ {countdown}";
            AutomationProperties.SetName(_resetText, $"Reset: {reset:g}");
        }
        _currentSection.Visibility = model.Current.IsVisible ? Visibility.Visible : Visibility.Collapsed;
        _weeklySection.Visibility = model.Weekly.IsVisible ? Visibility.Visible : Visibility.Collapsed;
        _currentLabel.Text = currentLabel;
        _weeklyLabel.Text = weeklyLabel;
        _currentPercent.Text = model.Current.Percent;
        _weeklyPercent.Text = model.Weekly.Percent;
    }
}
