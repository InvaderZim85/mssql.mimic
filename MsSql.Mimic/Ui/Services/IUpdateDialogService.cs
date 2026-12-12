using MsSql.Mimic.Domain.Models;

namespace MsSql.Mimic.Ui.Services;

/// <summary>
/// Shows the update window.
/// </summary>
public interface IUpdateDialogService
{
    /// <summary>
    /// Shows the update window for the release. When the user chooses "install now", the setup is started and the
    /// application is closed.
    /// </summary>
    /// <param name="release">The release.</param>
    /// <returns>The awaitable task.</returns>
    Task ShowUpdateAsync(ReleaseInfo release);
}