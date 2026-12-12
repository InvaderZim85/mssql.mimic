using MsSql.Mimic.Ui.Theme;

namespace MsSql.Mimic.Ui.Dialogs;

/// <summary>
/// Controls an open progress dialog.
/// </summary>
public sealed class ProgressDialogController
{
    /// <summary>
    /// The window, which hosts the dialog.
    /// </summary>
    private readonly MediaLibWindow? _window;

    /// <summary>
    /// The dialog.
    /// </summary>
    private readonly MessageDialog? _dialog;

    /// <summary>
    /// Occurs when the user requests the cancellation.
    /// </summary>
    public event EventHandler? Canceled;

    /// <summary>
    /// Creates a new instance of the <see cref="ProgressDialogController"/>.
    /// </summary>
    /// <param name="window">The window, which hosts the dialog.</param>
    /// <param name="dialog">The dialog.</param>
    internal ProgressDialogController(MediaLibWindow? window, MessageDialog? dialog)
    {
        _window = window;
        _dialog = dialog;
        IsOpen = window is not null && dialog is not null;

        if (dialog is null)
            return;

        dialog.ResultSelected += (_, result) =>
        {
            if (result != MessageDialogResult.Negative || IsCanceled)
                return;

            IsCanceled = true;
            dialog.MarkCanceling();
            Canceled?.Invoke(this, EventArgs.Empty);
        };
    }

    /// <summary>
    /// Gets a value indicating whether the dialog is open.
    /// </summary>
    public bool IsOpen { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the user requested the cancellation.
    /// </summary>
    public bool IsCanceled { get; private set; }

    /// <summary>
    /// Sets the message of the dialog.
    /// </summary>
    /// <param name="message">The message.</param>
    public void SetMessage(string message)
    {
        _dialog?.SetCurrentValue(MessageDialog.MessageProperty, message);
    }

    /// <summary>
    /// Sets the title of the dialog.
    /// </summary>
    /// <param name="title">The title.</param>
    public void SetTitle(string title)
    {
        _dialog?.SetCurrentValue(MessageDialog.TitleProperty, title);
    }

    /// <summary>
    /// Closes the dialog.
    /// </summary>
    /// <returns>The awaitable task.</returns>
    public async Task CloseAsync()
    {
        if (!IsOpen || _window is null || _dialog is null)
            return;

        IsOpen = false;
        await _window.RemoveDialogAsync(_dialog);
    }
}