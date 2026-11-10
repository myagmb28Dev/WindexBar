using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WindexBar.Windows.UI;
using WindexBar.Windows.Views;

namespace WindexBar.Windows.Dialogs;

internal static class CodexUpdatePopup
{
    public static Window Create(
        Window owner,
        double scale,
        string title,
        FrameworkElement content,
        string? closeButtonText = null)
    {
        const double width = 360;
        var panel = new Grid { RowSpacing = 12, RequestedTheme = ElementTheme.Dark };
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 18,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap
        });
        var scroll = new ScrollViewer
        {
            Content = content,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = 320
        };
        Grid.SetRow(scroll, 1);
        panel.Children.Add(scroll);
        Button? closeButton = null;
        if (closeButtonText is not null)
        {
            closeButton = FeatureViewHelpers.CreateCompactButton(closeButtonText);
            closeButton.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetRow(closeButton, 2);
            panel.Children.Add(closeButton);
        }

        // Measure wrapped text at the popup width, independently of the mini HUD.
        panel.Measure(new global::Windows.Foundation.Size(width - 26, double.PositiveInfinity));
        var popup = OwnedPopupWindow.Create(
            owner, title, panel, scale, width,
            logicalHeight: Math.Max(150, panel.DesiredSize.Height + 26),
            verticalOffset: 0,
            onDeactivated: () => { });
        if (closeButton is not null)
        {
            closeButton.Click += (_, _) => popup.Close();
        }
        return popup;
    }
}
