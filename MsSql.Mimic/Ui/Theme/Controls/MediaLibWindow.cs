using MsSql.Mimic.Ui.Dialogs;

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shell;

namespace MsSql.Mimic.Ui.Theme;

/// <summary>
/// The window of the MediaLib theme (replacement for the MahApps <c>MetroWindow</c>).
/// </summary>
/// <remarks>
/// The window draws its own header (logo, application name, status area, header commands and caption buttons)
/// via <see cref="WindowChrome"/> and hosts the in-window dialogs (see <see cref="DialogCoordinator"/>).
/// </remarks>
[TemplatePart(Name = "Root", Type = typeof(Border))]
[TemplatePart(Name = "PART_ContentHost", Type = typeof(UIElement))]
[TemplatePart(Name = "PART_DialogHost", Type = typeof(Panel))]
public class MediaLibWindow : Window
{
    /// <summary>Identifies the <see cref="AppName"/> dependency property.</summary>
    public static readonly DependencyProperty AppNameProperty = DependencyProperty.Register(
        nameof(AppName), typeof(string), typeof(MediaLibWindow), new FrameworkPropertyMetadata("MSSQL.MIMIC"));

    /// <summary>Identifies the <see cref="AppSubtitle"/> dependency property.</summary>
    public static readonly DependencyProperty AppSubtitleProperty = DependencyProperty.Register(
        nameof(AppSubtitle), typeof(string), typeof(MediaLibWindow), new FrameworkPropertyMetadata("SQL TO C#"));

    /// <summary>Identifies the <see cref="HeaderContent"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderContentProperty = DependencyProperty.Register(
        nameof(HeaderContent), typeof(object), typeof(MediaLibWindow), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="HeaderCommands"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderCommandsProperty = DependencyProperty.Register(
        nameof(HeaderCommands), typeof(object), typeof(MediaLibWindow), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="HeaderHeight"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderHeightProperty = DependencyProperty.Register(
        nameof(HeaderHeight), typeof(double), typeof(MediaLibWindow),
        new FrameworkPropertyMetadata(80d, (d, _) => ((MediaLibWindow)d).UpdateChrome()));

    /// <summary>Identifies the <see cref="ShowMinimizeButton"/> dependency property.</summary>
    public static readonly DependencyProperty ShowMinimizeButtonProperty = DependencyProperty.Register(
        nameof(ShowMinimizeButton), typeof(bool), typeof(MediaLibWindow), new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ShowMaximizeButton"/> dependency property.</summary>
    public static readonly DependencyProperty ShowMaximizeButtonProperty = DependencyProperty.Register(
        nameof(ShowMaximizeButton), typeof(bool), typeof(MediaLibWindow), new FrameworkPropertyMetadata(true));

    /// <summary>
    /// Contains the overlay of every open dialog.
    /// </summary>
    private readonly Dictionary<MessageDialog, FrameworkElement> _dialogOverlays = [];

    /// <summary>
    /// The root border of the template (gets a padding while the window is maximized).
    /// </summary>
    private Border? _root;

    /// <summary>
    /// The host of the window content (blurred while a dialog is open).
    /// </summary>
    private UIElement? _contentHost;

    /// <summary>
    /// The host of the dialogs.
    /// </summary>
    private Panel? _dialogHost;

    /// <summary>
    /// The element, which had the keyboard focus before the first dialog was opened.
    /// </summary>
    private IInputElement? _focusBeforeDialog;

    /// <summary>
    /// Creates a new instance of the <see cref="MediaLibWindow"/>.
    /// </summary>
    public MediaLibWindow()
    {
        // Implicit styles do not apply to derived window classes, so the style is referenced explicitly.
        SetResourceReference(StyleProperty, typeof(MediaLibWindow));

        UpdateChrome();

        CommandBindings.Add(new CommandBinding(SystemCommands.CloseWindowCommand, (_, _) => SystemCommands.CloseWindow(this)));
        CommandBindings.Add(new CommandBinding(SystemCommands.MinimizeWindowCommand, (_, _) => SystemCommands.MinimizeWindow(this)));
        CommandBindings.Add(new CommandBinding(SystemCommands.MaximizeWindowCommand, (_, _) => SystemCommands.MaximizeWindow(this)));
        CommandBindings.Add(new CommandBinding(SystemCommands.RestoreWindowCommand, (_, _) => SystemCommands.RestoreWindow(this)));
    }

    /// <summary>Gets or sets the application name shown in the header.</summary>
    public string AppName
    {
        get => (string)GetValue(AppNameProperty);
        set => SetValue(AppNameProperty, value);
    }

    /// <summary>Gets or sets the subtitle below the application name.</summary>
    public string AppSubtitle
    {
        get => (string)GetValue(AppSubtitleProperty);
        set => SetValue(AppSubtitleProperty, value);
    }

    /// <summary>Gets or sets the status area of the header (right side).</summary>
    public object? HeaderContent
    {
        get => GetValue(HeaderContentProperty);
        set => SetValue(HeaderContentProperty, value);
    }

    /// <summary>Gets or sets the header commands (icon buttons next to the caption buttons).</summary>
    public object? HeaderCommands
    {
        get => GetValue(HeaderCommandsProperty);
        set => SetValue(HeaderCommandsProperty, value);
    }

    /// <summary>Gets or sets the height of the header (which is also the draggable caption area).</summary>
    public double HeaderHeight
    {
        get => (double)GetValue(HeaderHeightProperty);
        set => SetValue(HeaderHeightProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the minimize button is visible.</summary>
    public bool ShowMinimizeButton
    {
        get => (bool)GetValue(ShowMinimizeButtonProperty);
        set => SetValue(ShowMinimizeButtonProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the maximize / restore button is visible.</summary>
    public bool ShowMaximizeButton
    {
        get => (bool)GetValue(ShowMaximizeButtonProperty);
        set => SetValue(ShowMaximizeButtonProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _root = GetTemplateChild("Root") as Border;
        _contentHost = GetTemplateChild("PART_ContentHost") as UIElement;
        _dialogHost = GetTemplateChild("PART_DialogHost") as Panel;

        UpdateMaximizedPadding();
    }

    /// <inheritdoc />
    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        UpdateMaximizedPadding();
    }

    /// <inheritdoc />
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        UpdateMaximizedPadding();
    }

    #region Dialogs

    /// <summary>
    /// Shows a message dialog inside the window.
    /// </summary>
    /// <param name="title">The title.</param>
    /// <param name="message">The message.</param>
    /// <param name="style">The button style.</param>
    /// <param name="settings">The dialog settings.</param>
    /// <returns>The result of the dialog.</returns>
    internal Task<MessageDialogResult> ShowMessageDialogAsync(string title, string message, MessageDialogStyle style,
        DialogSettings settings)
    {
        var dialog = new MessageDialog
        {
            Title = title,
            Message = message,
            AffirmativeText = settings.AffirmativeButtonText,
            NegativeText = settings.NegativeButtonText,
            ShowNegative = style == MessageDialogStyle.AffirmativeAndNegative
        };

        var tcs = new TaskCompletionSource<MessageDialogResult>();

        dialog.ResultSelected += async (_, result) =>
        {
            await RemoveDialogAsync(dialog);
            tcs.TrySetResult(result);
        };

        AddDialog(dialog);

        return tcs.Task;
    }

    /// <summary>
    /// Shows a progress dialog inside the window.
    /// </summary>
    /// <param name="title">The title.</param>
    /// <param name="message">The message.</param>
    /// <param name="isCancelable">true to show a cancel button.</param>
    /// <returns>The controller of the dialog.</returns>
    internal ProgressDialogController ShowProgressDialog(string title, string message, bool isCancelable)
    {
        var dialog = new MessageDialog
        {
            Title = title,
            Message = message,
            IsProgress = true,
            ShowAffirmative = false,
            ShowNegative = isCancelable,
            NegativeText = "Cancel"
        };

        var controller = new ProgressDialogController(this, dialog);
        AddDialog(dialog);
        return controller;
    }

    /// <summary>
    /// Adds the dialog to the dialog host.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    private void AddDialog(MessageDialog dialog)
    {
        ApplyTemplate();

        if (_dialogHost is null)
            throw new InvalidOperationException("The window template does not contain a 'PART_DialogHost'.");

        if (_dialogOverlays.Count == 0)
            _focusBeforeDialog = Keyboard.FocusedElement;

        var overlay = new Grid
        {
            Background = TryFindResource("Brush.Overlay") as Brush ?? new SolidColorBrush(Color.FromArgb(0xCC, 2, 4, 8)),
            Opacity = 0
        };
        KeyboardNavigation.SetTabNavigation(overlay, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(overlay, KeyboardNavigationMode.Cycle);

        var slide = new TranslateTransform(0, 8);
        dialog.RenderTransform = slide;
        overlay.Children.Add(dialog);

        _dialogOverlays[dialog] = overlay;
        _dialogHost.Children.Add(overlay);
        UpdateDialogState();

        var duration = TimeSpan.FromMilliseconds(180);
        overlay.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration));
        slide.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(8, 0, duration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    /// <summary>
    /// Removes the dialog from the dialog host.
    /// </summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns>The awaitable task.</returns>
    internal async Task RemoveDialogAsync(MessageDialog dialog)
    {
        if (!_dialogOverlays.Remove(dialog, out var overlay))
            return;

        var tcs = new TaskCompletionSource();
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(120));
        fade.Completed += (_, _) => tcs.TrySetResult();
        overlay.BeginAnimation(OpacityProperty, fade);

        await tcs.Task;

        _dialogHost?.Children.Remove(overlay);
        UpdateDialogState();

        if (_dialogOverlays.Count != 0)
            return;

        // Restore the previous focus
        if (_focusBeforeDialog is UIElement { IsVisible: true } element)
            element.Focus();

        _focusBeforeDialog = null;
    }

    /// <summary>
    /// Blurs the window content while at least one dialog is open.
    /// </summary>
    private void UpdateDialogState()
    {
        if (_contentHost is null)
            return;

        _contentHost.Effect = _dialogOverlays.Count > 0
            ? new BlurEffect { Radius = 4, KernelType = KernelType.Gaussian }
            : null;
    }

    #endregion

    #region Window chrome

    /// <summary>
    /// Sets the window chrome (custom header, native resize border and shadow).
    /// </summary>
    private void UpdateChrome()
    {
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = HeaderHeight,
            ResizeBorderThickness = new Thickness(6),
            GlassFrameThickness = new Thickness(0, 0, 0, 1),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false
        });
    }

    /// <summary>
    /// Compensates the invisible frame of a maximized window. Windows positions a maximized window with a custom chrome
    /// partly outside of the screen (by the size of the resize frame), so the header and the caption buttons would be cut off.
    /// </summary>
    private void UpdateMaximizedPadding()
    {
        if (_root is null)
            return;

        if (WindowState != WindowState.Maximized)
        {
            _root.Padding = new Thickness(0);
            return;
        }

        var dpi = VisualTreeHelper.GetDpi(this);
        var frame = NativeMethods.GetMaximizedFrameSize(dpi.PixelsPerInchX);

        _root.Padding = new Thickness(
            frame.Width / dpi.DpiScaleX,
            frame.Height / dpi.DpiScaleY,
            frame.Width / dpi.DpiScaleX,
            frame.Height / dpi.DpiScaleY);
    }

    /// <summary>
    /// Provides the native functions for the window chrome.
    /// </summary>
    private static class NativeMethods
    {
        private const int SmCxFrame = 32;
        private const int SmCyFrame = 33;
        private const int SmCxPaddedBorder = 92;

        /// <summary>
        /// Gets the size (in pixels) of the frame, which lies outside of the screen when a window is maximized.
        /// </summary>
        /// <param name="dpi">The dpi of the monitor.</param>
        /// <returns>The width (left / right) and height (top / bottom) of the frame.</returns>
        public static Size GetMaximizedFrameSize(double dpi)
        {
            try
            {
                var dpiValue = (uint)Math.Round(dpi);
                var padded = GetSystemMetricsForDpi(SmCxPaddedBorder, dpiValue);

                return new Size(
                    GetSystemMetricsForDpi(SmCxFrame, dpiValue) + padded,
                    GetSystemMetricsForDpi(SmCyFrame, dpiValue) + padded);
            }
            catch (EntryPointNotFoundException)
            {
                // Windows versions before Windows 10 (1607)
                var padded = GetSystemMetrics(SmCxPaddedBorder);
                return new Size(GetSystemMetrics(SmCxFrame) + padded, GetSystemMetrics(SmCyFrame) + padded);
            }
        }

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetricsForDpi(int index, uint dpi);
    }

    #endregion
}
