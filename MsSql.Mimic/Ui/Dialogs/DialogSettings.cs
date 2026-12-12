namespace MsSql.Mimic.Ui.Dialogs;

/// <summary>
/// The settings of a message dialog.
/// </summary>
public sealed class DialogSettings
{
    /// <summary>
    /// Gets or sets the text of the affirmative button.
    /// </summary>
    public string AffirmativeButtonText { get; init; } = "OK";

    /// <summary>
    /// Gets or sets the text of the negative button.
    /// </summary>
    public string NegativeButtonText { get; init; } = "Cancel";
}