using Microsoft.Extensions.DependencyInjection;

using MsSql.Mimic.Application.Services;
using MsSql.Mimic.Domain.Models;
using MsSql.Mimic.Ui.View;

using System.Windows;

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

/// <summary>
/// The default implementation of the <see cref="IUpdateDialogService"/>.
/// </summary>
/// <param name="serviceProvider">The service provider.</param>
public sealed class UpdateWindowService(IServiceProvider serviceProvider) : IUpdateDialogService
{
    /// <inheritdoc />
    public async Task ShowUpdateAsync(ReleaseInfo release)
    {
        var window = serviceProvider.GetRequiredService<UpdateWindow>();
        await window.ViewModel.InitAsync(release);

        // The main window is the owner (centered on top of it)
        var owner = System.Windows.Application.Current.MainWindow;
        if (owner is { IsLoaded: true } && owner != window)
            window.Owner = owner;
        else
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;

        window.ShowDialog();

        if (!window.ViewModel.InstallRequested || window.ViewModel.SetupPath is null)
            return;

        // Start the setup and close the application, so the setup can replace the files.
        // The setup starts the new version afterwards.
        UpdateService.StartInstaller(window.ViewModel.SetupPath);
        System.Windows.Application.Current.Shutdown();
    }
}
