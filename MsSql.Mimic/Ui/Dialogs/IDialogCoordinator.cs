namespace MsSql.Mimic.Ui.Dialogs;

/// <summary>
/// Provides the functions to show the in-window dialogs of the MediaLib theme.
/// </summary>
public interface IDialogCoordinator
{
    /// <summary>
    /// Shows a message dialog in the window, whose data context is the specified context.
    /// </summary>
    /// <param name="context">The data context (usually the view model) of the window.</param>
    /// <param name="title">The title.</param>
    /// <param name="message">The message.</param>
    /// <param name="style">The button style.</param>
    /// <param name="settings">The settings (optional).</param>
    /// <returns>The selected result.</returns>
    Task<MessageDialogResult> ShowMessageAsync(object context, string title, string message,
        MessageDialogStyle style = MessageDialogStyle.Affirmative, DialogSettings? settings = null);

    /// <summary>
    /// Shows a progress dialog in the window, whose data context is the specified context.
    /// </summary>
    /// <param name="context">The data context (usually the view model) of the window.</param>
    /// <param name="title">The title.</param>
    /// <param name="message">The message.</param>
    /// <param name="isCancelable">true to show a cancel button.</param>
    /// <returns>The controller of the dialog.</returns>
    Task<ProgressDialogController> ShowProgressAsync(object context, string title, string message, bool isCancelable = false);
}