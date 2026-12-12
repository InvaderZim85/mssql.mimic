using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace MsSql.Mimic.Ui.Theme;

/// <summary>
/// Selects a <see cref="SpacedTextBlock"/> template for string content, so that buttons, labels and column headers
/// render their text with letter spacing. Any other content uses the default template.
/// </summary>
public sealed class SpacedStringTemplateSelector : DataTemplateSelector
{
    /// <summary>
    /// The template, which shows a string with a <see cref="SpacedTextBlock"/>.
    /// </summary>
    private static readonly DataTemplate StringTemplate = CreateTemplate();

    /// <summary>
    /// Gets the shared instance.
    /// </summary>
    public static SpacedStringTemplateSelector Instance { get; } = new();

    /// <inheritdoc />
    public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
    {
        return item is string ? StringTemplate : null;
    }

    /// <summary>
    /// Creates the string template.
    /// </summary>
    /// <returns>The sealed template.</returns>
    private static DataTemplate CreateTemplate()
    {
        var factory = new FrameworkElementFactory(typeof(SpacedTextBlock));
        factory.SetBinding(SpacedTextBlock.TextProperty, new System.Windows.Data.Binding());

        var template = new DataTemplate { VisualTree = factory };
        template.Seal();
        return template;
    }
}

/// <summary>
/// The section header of a panel: spaced upper case title, a hairline and an optional note (e.g. <c>TOP 32 / 79</c>).
/// </summary>
[TemplatePart(Name = "PART_Title", Type = typeof(FrameworkElement))]
public class HudHeader : Control
{
    /// <summary>Identifies the <see cref="Text"/> dependency property.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(HudHeader), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Note"/> dependency property.</summary>
    public static readonly DependencyProperty NoteProperty = DependencyProperty.Register(
        nameof(Note), typeof(string), typeof(HudHeader), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Command"/> dependency property.</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        nameof(Command), typeof(ICommand), typeof(HudHeader), new FrameworkPropertyMetadata(null));

    /// <summary>
    /// The title element of the template.
    /// </summary>
    private FrameworkElement? _title;

    /// <summary>Gets or sets the header text.</summary>
    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets the small note on the right side.</summary>
    public string? Note
    {
        get => (string?)GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    /// <summary>Gets or sets the command, which is executed when the title is clicked.</summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_title is not null)
            _title.MouseLeftButtonUp -= OnTitleClick;

        base.OnApplyTemplate();

        _title = GetTemplateChild("PART_Title") as FrameworkElement;
        if (_title is not null)
            _title.MouseLeftButtonUp += OnTitleClick;
    }

    /// <summary>
    /// Executes the command when the title was clicked.
    /// </summary>
    private void OnTitleClick(object sender, MouseButtonEventArgs e)
    {
        if (Command?.CanExecute(null) == true)
            Command.Execute(null);
    }
}

/// <summary>
/// A MediaLib panel: translucent background, chamfered corners, a glowing accent bar and a section header.
/// The accent color is controlled with <see cref="Assist.AccentProperty"/>.
/// </summary>
public class HudPanel : ContentControl
{
    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(HudPanel), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Note"/> dependency property.</summary>
    public static readonly DependencyProperty NoteProperty = DependencyProperty.Register(
        nameof(Note), typeof(string), typeof(HudPanel), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="TitleCommand"/> dependency property.</summary>
    public static readonly DependencyProperty TitleCommandProperty = DependencyProperty.Register(
        nameof(TitleCommand), typeof(ICommand), typeof(HudPanel), new FrameworkPropertyMetadata(null));

    /// <summary>Gets or sets the panel title.</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the small note in the header.</summary>
    public string? Note
    {
        get => (string?)GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    /// <summary>Gets or sets the command, which is executed when the title is clicked.</summary>
    public ICommand? TitleCommand
    {
        get => (ICommand?)GetValue(TitleCommandProperty);
        set => SetValue(TitleCommandProperty, value);
    }
}

/// <summary>
/// A panel, which slides in from the right side of the window (replacement for the MahApps flyout).
/// </summary>
[TemplatePart(Name = "PART_CloseButton", Type = typeof(ButtonBase))]
public class Flyout : ContentControl
{
    /// <summary>Identifies the <see cref="IsOpen"/> dependency property.</summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen), typeof(bool), typeof(Flyout),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(Flyout), new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the <see cref="Code"/> dependency property.</summary>
    public static readonly DependencyProperty CodeProperty = DependencyProperty.Register(
        nameof(Code), typeof(string), typeof(Flyout), new FrameworkPropertyMetadata(null));

    /// <summary>
    /// The transform used for the slide animation.
    /// </summary>
    private readonly TranslateTransform _translate = new();

    /// <summary>
    /// The close button of the template.
    /// </summary>
    private ButtonBase? _closeButton;

    /// <summary>
    /// Creates a new instance of the <see cref="Flyout"/>.
    /// </summary>
    public Flyout()
    {
        RenderTransform = _translate;
        Visibility = Visibility.Collapsed;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || !IsOpen)
                return;

            SetCurrentValue(IsOpenProperty, false);
            e.Handled = true;
        };
    }

    /// <summary>Gets or sets a value indicating whether the flyout is visible.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>Gets or sets the title.</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the small code line above the title (e.g. <c>// TELEMETRY</c>).</summary>
    public string? Code
    {
        get => (string?)GetValue(CodeProperty);
        set => SetValue(CodeProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_closeButton is not null)
            _closeButton.Click -= OnCloseClick;

        base.OnApplyTemplate();

        _closeButton = GetTemplateChild("PART_CloseButton") as ButtonBase;
        if (_closeButton is not null)
            _closeButton.Click += OnCloseClick;
    }

    /// <summary>
    /// Closes the flyout.
    /// </summary>
    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsOpenProperty, false);
    }

    /// <summary>
    /// Starts the open / close animation.
    /// </summary>
    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Flyout)d).Animate((bool)e.NewValue);
    }

    /// <summary>
    /// Slides the flyout in or out.
    /// </summary>
    /// <param name="open">true to open the flyout, otherwise false.</param>
    private void Animate(bool open)
    {
        var distance = (double.IsNaN(Width) ? Math.Max(ActualWidth, 400) : Width) + 32;
        var duration = TimeSpan.FromMilliseconds(open ? 240 : 180);
        var ease = new CubicEase { EasingMode = open ? EasingMode.EaseOut : EasingMode.EaseIn };

        if (open)
        {
            Visibility = Visibility.Visible;

            _translate.BeginAnimation(TranslateTransform.XProperty,
                new DoubleAnimation(distance, 0, duration) { EasingFunction = ease });
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration));

            // Move the keyboard focus into the flyout (Esc closes it)
            Dispatcher.InvokeAsync(() => MoveFocus(new TraversalRequest(FocusNavigationDirection.First)), DispatcherPriority.Input);
            return;
        }

        var slide = new DoubleAnimation(0, distance, duration) { EasingFunction = ease };
        slide.Completed += (_, _) =>
        {
            if (!IsOpen)
                Visibility = Visibility.Collapsed;
        };

        _translate.BeginAnimation(TranslateTransform.XProperty, slide);
        BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, duration));
    }
}

/// <summary>
/// A text block, which shows the current system time (the <c>SYSTEMZEIT</c> of MediaLib).
/// </summary>
public sealed class SystemClock : TextBlock
{
    /// <summary>
    /// The timer, which updates the time.
    /// </summary>
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    /// <summary>
    /// Creates a new instance of the <see cref="SystemClock"/>.
    /// </summary>
    public SystemClock()
    {
        _timer.Tick += (_, _) => UpdateTime();
        Loaded += (_, _) =>
        {
            UpdateTime();
            _timer.Start();
        };
        Unloaded += (_, _) => _timer.Stop();
    }

    /// <summary>
    /// Gets or sets the format of the time.
    /// </summary>
    public string Format { get; set; } = "dd.MM.yyyy · HH:mm:ss";

    /// <summary>
    /// Sets the current time.
    /// </summary>
    private void UpdateTime()
    {
        Text = DateTime.Now.ToString(Format);
    }
}

/// <summary>
/// Provides the commands used by the control templates of the theme.
/// </summary>
public static class ThemeCommands
{
    /// <summary>
    /// Registers the class command bindings.
    /// </summary>
    static ThemeCommands()
    {
        ClearText = new RoutedCommand(nameof(ClearText), typeof(ThemeCommands));

        CommandManager.RegisterClassCommandBinding(typeof(TextBox), new CommandBinding(ClearText, (sender, _) =>
        {
            if (sender is not TextBox textBox)
                return;

            textBox.Clear();
            textBox.Focus();
        }));
    }

    /// <summary>
    /// Gets the command, which clears the text of a text box (used by the clear button of the text box template).
    /// </summary>
    public static RoutedCommand ClearText { get; }
}
