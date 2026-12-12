namespace MsSql.Mimic.Ui.Dialogs;

/// <summary>
/// The possible results of a message dialog.
/// </summary>
public enum MessageDialogResult
{
    /// <summary>
    /// The dialog was canceled (e.g. no window was available).
    /// </summary>
    Canceled,

    /// <summary>
    /// The negative button (e.g. "Cancel" / "No") was selected.
    /// </summary>
    Negative,

    /// <summary>
    /// The affirmative button (e.g. "OK" / "Yes") was selected.
    /// </summary>
    Affirmative
}