using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LOHome.Views;

/// <summary>
/// One item in the left rail: an icon (plain, or white on a colored tile for the apps) over a small label.
/// Its look is the ControlTheme in RailItem.axaml, copied from RailItem() in the WPF app.
/// </summary>
public class RailItem : Button
{
    public static readonly StyledProperty<string?> GlyphProperty = AvaloniaProperty.Register<RailItem, string?>(nameof(Glyph));
    public static readonly StyledProperty<string?> LabelProperty = AvaloniaProperty.Register<RailItem, string?>(nameof(Label));
    public static readonly StyledProperty<IBrush?> TintProperty = AvaloniaProperty.Register<RailItem, IBrush?>(nameof(Tint));
    public static readonly StyledProperty<bool> IsSelectedProperty = AvaloniaProperty.Register<RailItem, bool>(nameof(IsSelected));

    /// <summary>Which page this item stands for ("recent", "writer", "settings", ...).</summary>
    public string Key { get; set; } = "";

    public string? Glyph { get => GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }
    public string? Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>Set for Writer, Calc, Impress and Draw: the icon sits on a tile of this color.</summary>
    public IBrush? Tint { get => GetValue(TintProperty); set => SetValue(TintProperty, value); }
    public bool IsSelected { get => GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }

    static RailItem()
    {
        IsSelectedProperty.Changed.AddClassHandler<RailItem>((x, e) => x.PseudoClasses.Set(":selected", x.IsSelected));
        TintProperty.Changed.AddClassHandler<RailItem>((x, e) => x.PseudoClasses.Set(":tinted", x.Tint != null));
        LabelProperty.Changed.AddClassHandler<RailItem>((x, e) => ToolTip.SetTip(x, x.Label));
    }
}
