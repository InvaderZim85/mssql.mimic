using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace MsSql.Mimic.Ui.Dialogs;

/// <summary>
/// The in-window dialog of the MediaLib theme (message, question or progress).
/// It is shown by the <see cref="DialogCoordinator"/>; the look is defined in <c>Ui/Theme/Controls.Window.xaml</c>.
/// </summary>
[TemplatePart(Name = "PART_Affirmative", Type = typeof(ButtonBase))]
[TemplatePart(Name = "PART_Negative", Type = typeof(ButtonBase))]
public class MessageDialog : Control
{
    /// <summary>Identifies the <see cref="Title"/> dependency property.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(MessageDialog), new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Identifies the <see cref="Message"/> dependency property.</summary>
    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
        nameof(Message), typeof(string), typeof(MessageDialog), new FrameworkPropertyMetadata(string.Empty));

    /// <summary>Identifies the <see cref="Code"/> dependency property.</summary>
    public static readonly DependencyProperty CodeProperty = DependencyProperty.Register(
        nameof(Code), typeof(string), typeof(MessageDialog), new FrameworkPropertyMetadata("// SYSTEM MESSAGE"));

    /// <summary>Identifies the <see cref="AffirmativeText"/> dependency property.</summary>
    public static readonly DependencyProperty AffirmativeTextProperty = DependencyProperty.Register(
        nameof(AffirmativeText), typeof(string), typeof(MessageDialog), new FrameworkPropertyMetadata("OK"));

    /// <summary>Identifies the <see cref="NegativeText"/> dependency property.</summary>
    public static readonly DependencyProperty NegativeTextProperty = DependencyProperty.Register(
        nameof(NegativeText), typeof(string), typeof(MessageDialog), new FrameworkPropertyMetadata("Cancel"));

    /// <summary>Identifies the <see cref="ShowAffirmative"/> dependency property.</summary>
    public static readonly DependencyProperty ShowAffirmativeProperty = DependencyProperty.Register(
        nameof(ShowAffirmative), typeof(bool), typeof(MessageDialog), new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="ShowNegative"/> dependency property.</summary>
    public static readonly DependencyProperty ShowNegativeProperty = DependencyProperty.Register(
        nameof(ShowNegative), typeof(bool), typeof(MessageDialog), new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsProgress"/> dependency property.</summary>
    public static readonly DependencyProperty IsProgressProperty = DependencyProperty.Register(
        nameof(IsProgress), typeof(bool), typeof(MessageDialog), new FrameworkPropertyMetadata(false));

    /// <summary>
    /// The affirmative button of the template.
    /// </summary>
    private ButtonBase? _affirmative;

    /// <summary>
    /// The negative button of the template.
    /// </summary>
    private ButtonBase? _negative;

    /// <summary>
    /// true when the (message) dialog already has a result.
    /// </summary>
    private bool _hasResult;

    /// <summary>
    /// Occurs when the user selects a button (or presses Enter / Esc).
    /// </summary>
    internal event EventHandler<MessageDialogResult>? ResultSelected;

    /// <summary>
    /// Creates a new instance of the <see cref="MessageDialog"/>.
    /// </summary>
    public MessageDialog()
    {
        Focusable = true;
        Loaded += (_, _) => FocusDefaultButton();
    }

    /// <summary>Gets or sets the title.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the message.</summary>
    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    /// <summary>Gets or sets the small code line above the title.</summary>
    public string Code
    {
        get => (string)GetValue(CodeProperty);
        set => SetValue(CodeProperty, value);
    }

    /// <summary>Gets or sets the text of the affirmative button.</summary>
    public string AffirmativeText
    {
        get => (string)GetValue(AffirmativeTextProperty);
        set => SetValue(AffirmativeTextProperty, value);
    }

    /// <summary>Gets or sets the text of the negative button.</summary>
    public string NegativeText
    {
        get => (string)GetValue(NegativeTextProperty);
        set => SetValue(NegativeTextProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the affirmative button is visible.</summary>
    public bool ShowAffirmative
    {
        get => (bool)GetValue(ShowAffirmativeProperty);
        set => SetValue(ShowAffirmativeProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the negative button is visible.</summary>
    public bool ShowNegative
    {
        get => (bool)GetValue(ShowNegativeProperty);
        set => SetValue(ShowNegativeProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the dialog shows a progress indicator.</summary>
    public bool IsProgress
    {
        get => (bool)GetValue(IsProgressProperty);
        set => SetValue(IsProgressProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_affirmative is not null)
            _affirmative.Click -= OnAffirmativeClick;
        if (_negative is not null)
            _negative.Click -= OnNegativeClick;

        base.OnApplyTemplate();

        _affirmative = GetTemplateChild("PART_Affirmative") as ButtonBase;
        _negative = GetTemplateChild("PART_Negative") as ButtonBase;

        if (_affirmative is not null)
            _affirmative.Click += OnAffirmativeClick;
        if (_negative is not null)
            _negative.Click += OnNegativeClick;
    }

    /// <summary>
    /// Disables the negative (cancel) button after the cancellation was requested.
    /// </summary>
    internal void MarkCanceling()
    {
        SetCurrentValue(NegativeTextProperty, "Canceling...");

        _negative?.IsEnabled = false;
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        switch (e.Key)
        {
            case Key.Enter when ShowAffirmative:
                Select(MessageDialogResult.Affirmative);
                e.Handled = true;
                break;
            case Key.Escape when ShowNegative:
                Select(MessageDialogResult.Negative);
                e.Handled = true;
                break;
            case Key.Escape when ShowAffirmative:
                // Simple message: Esc closes the dialog
                Select(MessageDialogResult.Affirmative);
                e.Handled = true;
                break;
        }
    }

    /// <summary>
    /// Selects the affirmative result.
    /// </summary>
    private void OnAffirmativeClick(object sender, RoutedEventArgs e) => Select(MessageDialogResult.Affirmative);

    /// <summary>
    /// Selects the negative result.
    /// </summary>
    private void OnNegativeClick(object sender, RoutedEventArgs e) => Select(MessageDialogResult.Negative);

    /// <summary>
    /// Raises the <see cref="ResultSelected"/> event.
    /// </summary>
    /// <param name="result">The result.</param>
    private void Select(MessageDialogResult result)
    {
        // A progress dialog only reports the cancel request, a message dialog only reports one result.
        if (!IsProgress)
        {
            if (_hasResult)
                return;

            _hasResult = true;
        }

        ResultSelected?.Invoke(this, result);
    }

    /// <summary>
    /// Moves the keyboard focus to the default button.
    /// </summary>
    private void FocusDefaultButton()
    {
        if (ShowAffirmative && _affirmative is not null)
            _affirmative.Focus();
        else if (ShowNegative && _negative is not null)
            _negative.Focus();
        else
            Focus();
    }
}
