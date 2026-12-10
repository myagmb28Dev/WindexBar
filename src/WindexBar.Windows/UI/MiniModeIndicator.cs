using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Shapes;
using WindexBar.Windows.Views;

namespace WindexBar.Windows.UI;

internal sealed class MiniModeIndicator : Grid
{
    public TextBlock Label { get; } = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
    public ToggleButton Button { get; }

    public MiniModeIndicator(bool compact = false, bool green = false)
    {
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Children.Add(Label);
        var light = new Ellipse { Width = 8, Height = 8 };
        Button = new ToggleButton
        {
            Width = 24, Height = 24, MinWidth = 24, MinHeight = 24,
            Padding = new Thickness(0), CornerRadius = new CornerRadius(12),
            Background = FeatureViewHelpers.Brush(0xFF, 0x2A, 0x25, 0x30),
            BorderBrush = FeatureViewHelpers.Brush(0xFF, 0x69, 0x58, 0x78),
            Content = light
        };
        if (compact)
        {
            Label.FontSize = 11;
            Label.Foreground = FeatureViewHelpers.Brush(0xFF, 0xD4, 0xCD, 0xDD);
            Button.Width = Button.Height = Button.MinWidth = Button.MinHeight = 20;
            Button.CornerRadius = new CornerRadius(10);
            light.Width = light.Height = 6;
            foreach (var state in new[] { "", "PointerOver", "Pressed" })
            {
                Button.Resources[$"ToggleButtonBackgroundChecked{state}"] =
                    FeatureViewHelpers.Brush(0xFF, 0x2A, 0x25, 0x30);
                Button.Resources[$"ToggleButtonBorderBrushChecked{state}"] =
                    FeatureViewHelpers.Brush(0xFF, 0x59, 0x4E, 0x62);
            }
        }
        void UpdateLight() => light.Fill = Button.IsChecked == true
            ? green
                ? FeatureViewHelpers.Brush(0xFF, 0x55, 0xD9, 0x91)
                : FeatureViewHelpers.Brush(0xFF, 0xFF, 0x59, 0x64)
            : FeatureViewHelpers.Brush(0xFF, 0x59, 0x44, 0x4D);
        Button.Checked += (_, _) => UpdateLight();
        Button.Unchecked += (_, _) => UpdateLight();
        UpdateLight();
        SetColumn(Button, 1);
        Children.Add(Button);
    }

    public void SetLabel(string label)
    {
        Label.Text = label;
        AutomationProperties.SetName(Button, label);
        ToolTipService.SetToolTip(Button, label);
    }
}
