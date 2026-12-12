using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace MsSql.Mimic.Ui.Theme;

/// <summary>
/// Renders a line icon (24 x 24 design grid, like the SVG icons of MediaLib) in the current foreground color.
/// The stroke width is not scaled, so all icons keep the same crisp line weight.
/// </summary>
public class Icon : FrameworkElement
{
    /// <summary>Identifies the <see cref="Data"/> dependency property.</summary>
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data), typeof(Geometry), typeof(Icon),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="Size"/> dependency property.</summary>
    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size), typeof(double), typeof(Icon),
        new FrameworkPropertyMetadata(16d,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="ViewBoxSize"/> dependency property.</summary>
    public static readonly DependencyProperty ViewBoxSizeProperty = DependencyProperty.Register(
        nameof(ViewBoxSize), typeof(double), typeof(Icon),
        new FrameworkPropertyMetadata(24d, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="StrokeThickness"/> dependency property.</summary>
    public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(
        nameof(StrokeThickness), typeof(double), typeof(Icon),
        new FrameworkPropertyMetadata(1.6d, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="Filled"/> dependency property.</summary>
    public static readonly DependencyProperty FilledProperty = DependencyProperty.Register(
        nameof(Filled), typeof(bool), typeof(Icon),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="Foreground"/> dependency property.</summary>
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
        typeof(Icon),
        new FrameworkPropertyMetadata(SystemColors.ControlTextBrush,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets the geometry of the icon (in view box coordinates).</summary>
    public Geometry? Data
    {
        get => (Geometry?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    /// <summary>Gets or sets the rendered size of the icon.</summary>
    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Gets or sets the size of the design grid (default 24).</summary>
    public double ViewBoxSize
    {
        get => (double)GetValue(ViewBoxSizeProperty);
        set => SetValue(ViewBoxSizeProperty, value);
    }

    /// <summary>Gets or sets the stroke thickness.</summary>
    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the geometry is filled instead of stroked.</summary>
    public bool Filled
    {
        get => (bool)GetValue(FilledProperty);
        set => SetValue(FilledProperty, value);
    }

    /// <summary>Gets or sets the icon color.</summary>
    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <inheritdoc />
    protected override System.Windows.Size MeasureOverride(System.Windows.Size availableSize)
    {
        return new System.Windows.Size(Size, Size);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Data is null || ViewBoxSize <= 0)
            return;

        var scale = Size / ViewBoxSize;
        var offsetX = (RenderSize.Width - Size) / 2;
        var offsetY = (RenderSize.Height - Size) / 2;

        var geometry = Data.Clone();
        var transform = new TransformGroup();
        transform.Children.Add(new ScaleTransform(scale, scale));
        transform.Children.Add(new TranslateTransform(offsetX, offsetY));
        geometry.Transform = transform;

        if (Filled)
        {
            drawingContext.DrawGeometry(Foreground, null, geometry);
            return;
        }

        var pen = new Pen(Foreground, StrokeThickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };

        drawingContext.DrawGeometry(null, pen, geometry);
    }
}
