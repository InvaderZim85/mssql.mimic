using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace MsSql.Mimic.Ui.Theme;

/// <summary>
/// A lightweight text element that supports letter spacing (CSS <c>letter-spacing</c>) and upper case rendering.
/// WPF's <see cref="System.Windows.Controls.TextBlock"/> has no letter spacing, but the MediaLib design relies on it heavily.
/// </summary>
/// <remarks>
/// The text is rendered character by character. Long texts are trimmed with an ellipsis when there is not enough room.
/// </remarks>
public class SpacedTextBlock : FrameworkElement
{
    /// <summary>
    /// Identifies the <see cref="Text"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(SpacedTextBlock),
        new FrameworkPropertyMetadata(string.Empty,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    /// Identifies the <see cref="Tracking"/> dependency property (inherited from <see cref="Assist.TrackingProperty"/>).
    /// </summary>
    public static readonly DependencyProperty TrackingProperty = Assist.TrackingProperty.AddOwner(
        typeof(SpacedTextBlock),
        new FrameworkPropertyMetadata(0d,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure |
            FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    /// Identifies the <see cref="Uppercase"/> dependency property (inherited from <see cref="Assist.UppercaseProperty"/>).
    /// </summary>
    public static readonly DependencyProperty UppercaseProperty = Assist.UppercaseProperty.AddOwner(
        typeof(SpacedTextBlock),
        new FrameworkPropertyMetadata(false,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure |
            FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    /// Identifies the <see cref="Foreground"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
        typeof(SpacedTextBlock),
        new FrameworkPropertyMetadata(SystemColors.ControlTextBrush,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    /// Identifies the <see cref="FontFamily"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(
        typeof(SpacedTextBlock),
        new FrameworkPropertyMetadata(SystemFonts.MessageFontFamily,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure |
            FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    /// Identifies the <see cref="FontSize"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(
        typeof(SpacedTextBlock),
        new FrameworkPropertyMetadata(SystemFonts.MessageFontSize,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure |
            FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    /// Identifies the <see cref="FontWeight"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(
        typeof(SpacedTextBlock),
        new FrameworkPropertyMetadata(FontWeights.Normal,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure |
            FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    /// Identifies the <see cref="FontStyle"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty FontStyleProperty = TextElement.FontStyleProperty.AddOwner(
        typeof(SpacedTextBlock),
        new FrameworkPropertyMetadata(FontStyles.Normal,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure |
            FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    /// Identifies the <see cref="FontStretch"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty FontStretchProperty = TextElement.FontStretchProperty.AddOwner(
        typeof(SpacedTextBlock),
        new FrameworkPropertyMetadata(FontStretches.Normal,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure |
            FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>
    /// The formatted characters of the current text.
    /// </summary>
    private readonly List<FormattedText> _glyphs = [];

    /// <summary>
    /// The line height of the current font.
    /// </summary>
    private double _lineHeight;

    /// <summary>Gets or sets the text.</summary>
    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets the letter spacing in em (e.g. <c>0.2</c> = 20 % of the font size).</summary>
    public double Tracking
    {
        get => (double)GetValue(TrackingProperty);
        set => SetValue(TrackingProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the text is rendered in upper case.</summary>
    public bool Uppercase
    {
        get => (bool)GetValue(UppercaseProperty);
        set => SetValue(UppercaseProperty, value);
    }

    /// <summary>Gets or sets the foreground brush.</summary>
    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>Gets or sets the font family.</summary>
    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    /// <summary>Gets or sets the font size.</summary>
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <summary>Gets or sets the font weight.</summary>
    public FontWeight FontWeight
    {
        get => (FontWeight)GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    /// <summary>Gets or sets the font style.</summary>
    public FontStyle FontStyle
    {
        get => (FontStyle)GetValue(FontStyleProperty);
        set => SetValue(FontStyleProperty, value);
    }

    /// <summary>Gets or sets the font stretch.</summary>
    public FontStretch FontStretch
    {
        get => (FontStretch)GetValue(FontStretchProperty);
        set => SetValue(FontStretchProperty, value);
    }

    /// <summary>
    /// Gets the spacing between two characters in device independent pixels.
    /// </summary>
    private double Spacing => Tracking * FontSize;

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        BuildGlyphs();
        return new Size(GetFullWidth(), _lineHeight);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        // Rebuild, because the foreground brush is part of the formatted text.
        BuildGlyphs();

        if (_glyphs.Count == 0)
            return;

        var available = RenderSize.Width;
        var x = 0d;

        if (GetFullWidth() <= available + 0.5)
        {
            foreach (var glyph in _glyphs)
            {
                drawingContext.DrawText(glyph, new Point(x, 0));
                x += glyph.WidthIncludingTrailingWhitespace + Spacing;
            }

            return;
        }

        // Not enough room: trim the text and append an ellipsis
        var ellipsis = CreateFormattedText("…");
        var ellipsisWidth = ellipsis.WidthIncludingTrailingWhitespace;

        foreach (var glyph in _glyphs)
        {
            var width = glyph.WidthIncludingTrailingWhitespace;
            if (x + width + ellipsisWidth > available)
                break;

            drawingContext.DrawText(glyph, new Point(x, 0));
            x += width + Spacing;
        }

        drawingContext.DrawText(ellipsis, new Point(x, 0));
    }

    /// <summary>
    /// Creates the formatted text for every character of the current text.
    /// </summary>
    private void BuildGlyphs()
    {
        _glyphs.Clear();

        var text = Text ?? string.Empty;
        if (Uppercase)
            text = text.ToUpper(CultureInfo.CurrentCulture);

        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            _glyphs.Add(CreateFormattedText(enumerator.GetTextElement()));
        }

        _lineHeight = CreateFormattedText(" ").Height;
    }

    /// <summary>
    /// Gets the width of the complete text including the letter spacing.
    /// </summary>
    /// <returns>The width.</returns>
    private double GetFullWidth()
    {
        if (_glyphs.Count == 0)
            return 0;

        return _glyphs.Sum(s => s.WidthIncludingTrailingWhitespace) + Spacing * (_glyphs.Count - 1);
    }

    /// <summary>
    /// Creates a formatted text with the current font settings.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The formatted text.</returns>
    private FormattedText CreateFormattedText(string text)
    {
        return new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily, FontStyle, FontWeight, FontStretch),
            FontSize,
            Foreground,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
    }
}
