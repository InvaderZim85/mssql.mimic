using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MsSql.Mimic.Ui.Theme;

/// <summary>
/// A border with chamfered (cut) corners - the WPF counterpart of the <c>clip-path: polygon(...)</c> used by the
/// MediaLib panels, cards and buttons.
/// </summary>
/// <remarks>
/// The size of the cuts is defined by <see cref="Cuts"/>: <c>Left</c> = top left, <c>Top</c> = top right,
/// <c>Right</c> = bottom right and <c>Bottom</c> = bottom left.
/// </remarks>
public class CutBorder : Decorator
{
    /// <summary>Identifies the <see cref="Background"/> dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = Panel.BackgroundProperty.AddOwner(
        typeof(CutBorder),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="BorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(
        nameof(BorderBrush), typeof(Brush), typeof(CutBorder),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="BorderThickness"/> dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(
        nameof(BorderThickness), typeof(double), typeof(CutBorder),
        new FrameworkPropertyMetadata(1d,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="Padding"/> dependency property.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding), typeof(Thickness), typeof(CutBorder),
        new FrameworkPropertyMetadata(new Thickness(), FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the <see cref="Cuts"/> dependency property.</summary>
    public static readonly DependencyProperty CutsProperty = DependencyProperty.Register(
        nameof(Cuts), typeof(Thickness), typeof(CutBorder),
        new FrameworkPropertyMetadata(new Thickness(),
            FrameworkPropertyMetadataOptions.AffectsArrange | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="ClipToShape"/> dependency property.</summary>
    public static readonly DependencyProperty ClipToShapeProperty = DependencyProperty.Register(
        nameof(ClipToShape), typeof(bool), typeof(CutBorder),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>
    /// The size, which was used to create the current clip geometry.
    /// </summary>
    private Size _clipSize;

    /// <summary>Gets or sets the background brush.</summary>
    public Brush? Background
    {
        get => (Brush?)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>Gets or sets the border brush.</summary>
    public Brush? BorderBrush
    {
        get => (Brush?)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>Gets or sets the thickness of the border line.</summary>
    public double BorderThickness
    {
        get => (double)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>Gets or sets the padding between the border and the child.</summary>
    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>
    /// Gets or sets the size of the corner cuts (Left = top left, Top = top right, Right = bottom right, Bottom = bottom left).
    /// </summary>
    public Thickness Cuts
    {
        get => (Thickness)GetValue(CutsProperty);
        set => SetValue(CutsProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the child is clipped to the chamfered shape.</summary>
    public bool ClipToShape
    {
        get => (bool)GetValue(ClipToShapeProperty);
        set => SetValue(ClipToShapeProperty, value);
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size constraint)
    {
        var extra = GetExtraSize();

        if (Child is null)
            return extra;

        var available = new Size(
            Math.Max(0, constraint.Width - extra.Width),
            Math.Max(0, constraint.Height - extra.Height));

        Child.Measure(available);

        return new Size(Child.DesiredSize.Width + extra.Width, Child.DesiredSize.Height + extra.Height);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var border = BorderThickness;
        var padding = Padding;

        Child?.Arrange(new Rect(
            border + padding.Left,
            border + padding.Top,
            Math.Max(0, arrangeSize.Width - 2 * border - padding.Left - padding.Right),
            Math.Max(0, arrangeSize.Height - 2 * border - padding.Top - padding.Bottom)));

        if (ClipToShape)
        {
            if (_clipSize != arrangeSize || Clip is null)
            {
                Clip = CreateGeometry(new Rect(arrangeSize), Cuts);
                _clipSize = arrangeSize;
            }
        }
        else if (Clip is not null)
        {
            Clip = null;
        }

        return arrangeSize;
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext dc)
    {
        var size = RenderSize;
        if (size.Width <= 0 || size.Height <= 0)
            return;

        var border = BorderThickness;
        var brush = BorderBrush;

        if (Background is not null)
            dc.DrawGeometry(Background, null, CreateGeometry(new Rect(size), Cuts));

        if (brush is null || border <= 0)
            return;

        // The stroke is centered on the outline, so move it half the thickness inside.
        var half = border / 2;
        var strokeRect = new Rect(half, half, Math.Max(0, size.Width - border), Math.Max(0, size.Height - border));
        dc.DrawGeometry(null, new Pen(brush, border), CreateGeometry(strokeRect, Cuts));
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.Property == CutsProperty)
            _clipSize = Size.Empty;
    }

    /// <summary>
    /// Creates the polygon of the chamfered shape.
    /// </summary>
    /// <param name="rect">The bounds of the shape.</param>
    /// <param name="cuts">The size of the cuts.</param>
    /// <returns>The frozen geometry.</returns>
    public static Geometry CreateGeometry(Rect rect, Thickness cuts)
    {
        var max = Math.Min(rect.Width, rect.Height) / 2;
        var topLeft = Math.Min(cuts.Left, max);
        var topRight = Math.Min(cuts.Top, max);
        var bottomRight = Math.Min(cuts.Right, max);
        var bottomLeft = Math.Min(cuts.Bottom, max);

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(new Point(rect.Left + topLeft, rect.Top), true, true);
            ctx.PolyLineTo(
            [
                new Point(rect.Right - topRight, rect.Top),
                new Point(rect.Right, rect.Top + topRight),
                new Point(rect.Right, rect.Bottom - bottomRight),
                new Point(rect.Right - bottomRight, rect.Bottom),
                new Point(rect.Left + bottomLeft, rect.Bottom),
                new Point(rect.Left, rect.Bottom - bottomLeft),
                new Point(rect.Left, rect.Top + topLeft)
            ], true, true);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>
    /// Gets the size, which is needed by the border and the padding.
    /// </summary>
    /// <returns>The size.</returns>
    private Size GetExtraSize()
    {
        var border = BorderThickness;
        var padding = Padding;

        return new Size(2 * border + padding.Left + padding.Right, 2 * border + padding.Top + padding.Bottom);
    }
}
