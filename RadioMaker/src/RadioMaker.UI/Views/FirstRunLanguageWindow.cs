using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using RadioMaker.Localization;
using RadioMaker.UI.Localization;

namespace RadioMaker.UI.Views;

/// <summary>One-time language choice shown before the startup splash screen.</summary>
public sealed class FirstRunLanguageWindow : Window
{
    public event Action<string>? LanguageSelected;

    public FirstRunLanguageWindow()
    {
        var language = UiLanguages.DetectSystemLanguage();
        Title = LocalizationService.GetStringForLanguage("Loc.FirstRun.Title", language);
        Width = 490;
        Height = 210;
        MinWidth = Width;
        MinHeight = Height;
        MaxWidth = Width;
        MaxHeight = Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 12
        };
        foreach (var option in LocalizationService.Languages)
        {
            var button = new Button { Content = option.DisplayName, MinWidth = 125, Height = 42 };
            button.Click += (_, _) => LanguageSelected?.Invoke(option.Code);
            buttons.Children.Add(button);
        }

        Content = new Border
        {
            Padding = new Thickness(24),
            Child = new StackPanel
            {
                Spacing = 18,
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new TextBlock
                    {
                        Text = LocalizationService.GetStringForLanguage("Loc.FirstRun.Prompt", language),
                        TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        TextAlignment = Avalonia.Media.TextAlignment.Center
                    },
                    buttons,
                    new TextBlock
                    {
                        Text = LocalizationService.GetStringForLanguage("Loc.FirstRun.ChangeLater", language),
                        FontSize = 11,
                        Opacity = 0.75,
                        TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        TextAlignment = Avalonia.Media.TextAlignment.Center
                    }
                }
            }
        };
    }
}
