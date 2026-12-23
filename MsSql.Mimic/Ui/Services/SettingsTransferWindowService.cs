using Microsoft.Extensions.DependencyInjection;

using MsSql.Mimic.Ui.View;

using System.Windows;

namespace MsSql.Mimic.Ui.Services;

/// <summary>
/// The default implementation of the <see cref="ISettingsTransferDialogService"/>.
/// </summary>
/// <param name="serviceProvider">The service provider.</param>
public sealed class SettingsTransferWindowService(IServiceProvider serviceProvider) : ISettingsTransferDialogService
{
    /// <inheritdoc />
    public Task ShowExportAsync()
    {
        var window = serviceProvider.GetRequiredService<SettingsExportWindow>();

        SetOwner(window);
        window.ShowDialog();

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> ShowImportAsync()
    {
        var window = serviceProvider.GetRequiredService<SettingsImportWindow>();

        SetOwner(window);
        window.ShowDialog();

        return Task.FromResult(window.ViewModel.SettingsImported);
    }

    /// <summary>
    /// Sets the main window as owner (centered on top of it).
    /// </summary>
    /// <param name="window">The window which should be shown.</param>
    private static void SetOwner(Window window)
    {
        var owner = System.Windows.Application.Current.MainWindow;

        if (owner is { IsLoaded: true } && owner != window)
            window.Owner = owner;
        else
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
    }
}
