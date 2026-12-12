using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MsSql.Mimic.Ui.Theme;

/// <summary>
/// Provides attached properties that control the MediaLib look of the standard WPF controls
/// (accent color, letter spacing, upper case, watermark, prefix and clear button).
/// </summary>
public static class Assist
{
    /// <summary>
    /// The default accent color of the theme (<c>#FF5A2C</c>).
    /// </summary>
    private static readonly SolidColorBrush DefaultAccent = CreateFrozenBrush(Color.FromRgb(0xFF, 0x5A, 0x2C));

    #region Accent

    /// <summary>
    /// Identifies the inherited accent brush (the <c>--c</c> variable of the web page).
    /// Set it on a panel and every control inside uses the color for highlights.
    /// </summary>
    public static readonly DependencyProperty AccentProperty = DependencyProperty.RegisterAttached(
        "Accent", typeof(Brush), typeof(Assist),
        new FrameworkPropertyMetadata(DefaultAccent,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets the accent brush.</summary>
    public static Brush GetAccent(DependencyObject element) => (Brush)element.GetValue(AccentProperty);

    /// <summary>Sets the accent brush.</summary>
    public static void SetAccent(DependencyObject element, Brush value) => element.SetValue(AccentProperty, value);

    #endregion

    #region Tracking

    /// <summary>
    /// Identifies the inherited letter spacing in em (the CSS <c>letter-spacing</c>), used by <see cref="SpacedTextBlock"/>.
    /// </summary>
    public static readonly DependencyProperty TrackingProperty = DependencyProperty.RegisterAttached(
        "Tracking", typeof(double), typeof(Assist),
        new FrameworkPropertyMetadata(0d,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Gets the letter spacing in em.</summary>
    public static double GetTracking(DependencyObject element) => (double)element.GetValue(TrackingProperty);

    /// <summary>Sets the letter spacing in em.</summary>
    public static void SetTracking(DependencyObject element, double value) => element.SetValue(TrackingProperty, value);

    #endregion

    #region Uppercase

    /// <summary>
    /// Identifies the inherited flag that renders the text of a <see cref="SpacedTextBlock"/> in upper case.
    /// </summary>
    public static readonly DependencyProperty UppercaseProperty = DependencyProperty.RegisterAttached(
        "Uppercase", typeof(bool), typeof(Assist),
        new FrameworkPropertyMetadata(false,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Gets a value indicating whether the text is shown in upper case.</summary>
    public static bool GetUppercase(DependencyObject element) => (bool)element.GetValue(UppercaseProperty);

    /// <summary>Sets a value indicating whether the text is shown in upper case.</summary>
    public static void SetUppercase(DependencyObject element, bool value) => element.SetValue(UppercaseProperty, value);

    #endregion

    #region Watermark

    /// <summary>
    /// Identifies the watermark (placeholder) text of a text box.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty = DependencyProperty.RegisterAttached(
        "Watermark", typeof(string), typeof(Assist), new FrameworkPropertyMetadata(null));

    /// <summary>Gets the watermark text.</summary>
    public static string? GetWatermark(DependencyObject element) => (string?)element.GetValue(WatermarkProperty);

    /// <summary>Sets the watermark text.</summary>
    public static void SetWatermark(DependencyObject element, string? value) => element.SetValue(WatermarkProperty, value);

    #endregion

    #region Prefix

    /// <summary>
    /// Identifies the prefix of a text box (e.g. the <c>&gt;_</c> prompt of the search field).
    /// </summary>
    public static readonly DependencyProperty PrefixProperty = DependencyProperty.RegisterAttached(
        "Prefix", typeof(string), typeof(Assist), new FrameworkPropertyMetadata(null));

    /// <summary>Gets the prefix.</summary>
    public static string? GetPrefix(DependencyObject element) => (string?)element.GetValue(PrefixProperty);

    /// <summary>Sets the prefix.</summary>
    public static void SetPrefix(DependencyObject element, string? value) => element.SetValue(PrefixProperty, value);

    #endregion

    #region ClearButton

    /// <summary>
    /// Identifies the flag that shows a clear button inside a text box as soon as it contains text.
    /// </summary>
    public static readonly DependencyProperty ClearButtonProperty = DependencyProperty.RegisterAttached(
        "ClearButton", typeof(bool), typeof(Assist), new FrameworkPropertyMetadata(false));

    /// <summary>Gets a value indicating whether the clear button is shown.</summary>
    public static bool GetClearButton(DependencyObject element) => (bool)element.GetValue(ClearButtonProperty);

    /// <summary>Sets a value indicating whether the clear button is shown.</summary>
    public static void SetClearButton(DependencyObject element, bool value) => element.SetValue(ClearButtonProperty, value);

    #endregion

    #region SelectAllOnFocus

    /// <summary>
    /// Identifies the flag that selects the whole text when the text box gets the focus
    /// (via mouse click or keyboard).
    /// </summary>
    public static readonly DependencyProperty SelectAllOnFocusProperty = DependencyProperty.RegisterAttached(
        "SelectAllOnFocus", typeof(bool), typeof(Assist),
        new FrameworkPropertyMetadata(false, OnSelectAllOnFocusChanged));

    /// <summary>Gets a value indicating whether the text is selected on focus.</summary>
    public static bool GetSelectAllOnFocus(DependencyObject element) => (bool)element.GetValue(SelectAllOnFocusProperty);

    /// <summary>Sets a value indicating whether the text is selected on focus.</summary>
    public static void SetSelectAllOnFocus(DependencyObject element, bool value) => element.SetValue(SelectAllOnFocusProperty, value);

    /// <summary>
    /// Adds / removes the event handlers.
    /// </summary>
    private static void OnSelectAllOnFocusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox textBox)
            return;

        textBox.GotKeyboardFocus -= OnGotKeyboardFocus;
        textBox.PreviewMouseLeftButtonDown -= OnPreviewMouseLeftButtonDown;

        if (e.NewValue is not true)
            return;

        textBox.GotKeyboardFocus += OnGotKeyboardFocus;
        textBox.PreviewMouseLeftButtonDown += OnPreviewMouseLeftButtonDown;
    }

    /// <summary>
    /// Selects the whole text (keyboard: Tab, mouse: see below).
    /// </summary>
    private static void OnGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is TextBox textBox)
            textBox.SelectAll();
    }

    /// <summary>
    /// Handles the first click: sets the focus and prevents the text box from replacing
    /// the selection with the caret at the click position.
    /// </summary>
    private static void OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not TextBox textBox || textBox.IsKeyboardFocusWithin)
            return;

        // A click on the clear button (or another element inside the template) is not handled here
        if (e.OriginalSource is DependencyObject source && FindAncestor<System.Windows.Controls.Primitives.ButtonBase>(source) is not null)
            return;

        textBox.Focus(); // GotKeyboardFocus -> SelectAll()
        e.Handled = true;
    }

    /// <summary>
    /// Searches the visual tree upwards for an element of the specified type.
    /// </summary>
    private static T? FindAncestor<T>(DependencyObject? element) where T : DependencyObject
    {
        while (element is not null and not TextBox)
        {
            if (element is T match)
                return match;

            element = VisualTreeHelper.GetParent(element);
        }

        return null;
    }

    #endregion

    /// <summary>
    /// Creates a frozen solid color brush.
    /// </summary>
    /// <param name="color">The color of the brush.</param>
    /// <returns>The frozen brush.</returns>
    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
