using WindexBar.Core.Config;
using WindexBar.Windows.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WindexBar.Windows.Views;

internal sealed class StyleViewControl : UserControl
{
    public StyleViewControl(Button quitButton)
    {
        var root = new Grid { RowSpacing = 8 };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Content = FeatureViewHelpers.CreateCard(root);

        ScrollViewer = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollMode = ScrollMode.Auto
        };
        root.Children.Add(ScrollViewer);

        var content = new StackPanel { Spacing = 6 };
        ScrollViewer.Content = content;

        TitleText = new TextBlock
        {
            Text = "Style",
            FontSize = 16,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
        };
        FeatureViewHelpers.AttachHomeNavigation(TitleText, () => HomeRequested?.Invoke(this, EventArgs.Empty));
        content.Children.Add(TitleText);
        content.Children.Add(FeatureViewHelpers.CreateDivider());

        PreviewGauge = HudViewControl.CreateGauge("style-preview", 68);
        PreviewGauge.Track.Margin = new Thickness(0, 4, 0, 5);
        content.Children.Add(PreviewGauge.Track);

        ThicknessComboBox = CreateComboBox(
            ("Thin", "thin"),
            ("Default", StyleConfig.DefaultGaugeThickness),
            ("Thick", "thick"));
        ThicknessLabelText = AddOptionRow(content, "Gauge thickness", ThicknessComboBox);
        ColorButton = new Button
        {
            MinWidth = 0, MinHeight = 24, Height = 24, FontSize = 11,
            Padding = new Thickness(8, 0, 8, 0),
            HorizontalAlignment = HorizontalAlignment.Right
        };
        ColorLabelText = AddOptionRow(content, "Gauge color", ColorButton);
        AnimationComboBox = CreateComboBox(
            ("Smooth", StyleConfig.DefaultGaugeAnimation),
            ("Fast", "fast"),
            ("Off", "off"));
        AnimationLabelText = AddOptionRow(content, "Animation", AnimationComboBox);

        MiniModeToggle = new MiniModeIndicator();
        MiniModeToggle.SetLabel("Mini mode");
        content.Children.Add(FeatureViewHelpers.CreateDivider());
        content.Children.Add(MiniModeToggle);

        var buttons = new Grid { ColumnSpacing = 6 };
        buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        buttons.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(buttons, 1);
        root.Children.Add(buttons);
        SaveButton = FeatureViewHelpers.CreateCompactButton("Save");
        SaveButton.HorizontalAlignment = HorizontalAlignment.Left;
        buttons.Children.Add(SaveButton);
        quitButton.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(quitButton, 1);
        buttons.Children.Add(quitButton);
    }

    public event EventHandler? HomeRequested;
    public ScrollViewer ScrollViewer { get; }
    public TextBlock TitleText { get; }
    public TextBlock ThicknessLabelText { get; }
    public TextBlock ColorLabelText { get; }
    public TextBlock AnimationLabelText { get; }
    public ComboBox ThicknessComboBox { get; }
    public ComboBox AnimationComboBox { get; }
    public Button ColorButton { get; }
    public Button SaveButton { get; }
    public MiniModeIndicator MiniModeToggle { get; }
    public GaugeBar PreviewGauge { get; }

    private static ComboBox CreateComboBox(params (string Label, string Value)[] options)
    {
        var comboBox = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            MinWidth = 0, MinHeight = 24, Height = 24, FontSize = 11,
            Padding = new Thickness(8, 0, 24, 0)
        };
        foreach (var option in options)
        {
            comboBox.Items.Add(new ComboBoxItem { Content = option.Label, Tag = option.Value });
        }
        return comboBox;
    }

    private static TextBlock AddOptionRow(StackPanel root, string label, FrameworkElement control)
    {
        var row = new StackPanel { Spacing = 2 };
        var labelText = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, FontSize = 12 };
        row.Children.Add(labelText);
        control.HorizontalAlignment = HorizontalAlignment.Stretch;
        control.MinWidth = 0;
        row.Children.Add(control);
        root.Children.Add(row);
        return labelText;
    }
}
