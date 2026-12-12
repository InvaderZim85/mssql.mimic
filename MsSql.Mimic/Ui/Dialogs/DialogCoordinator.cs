using MsSql.Mimic.Ui.Theme;

using System.Windows;

namespace MsSql.Mimic.Ui.Dialogs;

/// <summary>
/// The default implementation of the <see cref="IDialogCoordinator"/> (replacement for the MahApps dialog coordinator).
/// </summary>
/// <remarks>
/// The window is determined by its data context, so no registration in the XAML is required.
/// </remarks>
public sealed class DialogCoordinator : IDialogCoordinator
{
    /// <summary>
    /// Gets the shared instance.
    /// </summary>
    public static DialogCoordinator Instance { get; } = new();

    /// <inheritdoc />
    public Task<MessageDialogResult> ShowMessageAsync(object context, string title, string message,
        MessageDialogStyle style = MessageDialogStyle.Affirmative, DialogSettings? settings = null)
    {
        var dispatcher = System.Windows.Application.Current.Dispatcher;
        if (!dispatcher.CheckAccess())
            return dispatcher.InvokeAsync(() => ShowMessageAsync(context, title, message, style, settings)).Task.Unwrap();

        settings ??= new DialogSettings();

        var window = FindWindow(context);
        if (window is not null)
            return window.ShowMessageDialogAsync(title, message, style, settings);

        // Fallback: no themed window available
        var buttons = style == MessageDialogStyle.AffirmativeAndNegative ? MessageBoxButton.OKCancel : MessageBoxButton.OK;
        var result = MessageBox.Show(message, title, buttons);

        return Task.FromResult(result is MessageBoxResult.OK or MessageBoxResult.Yes
            ? MessageDialogResult.Affirmative
            : MessageDialogResult.Negative);
    }

    /// <inheritdoc />
    public Task<ProgressDialogController> ShowProgressAsync(object context, string title, string message,
        bool isCancelable = false)
    {
        var dispatcher = System.Windows.Application.Current.Dispatcher;
        if (!dispatcher.CheckAccess())
            return dispatcher.InvokeAsync(() => ShowProgressAsync(context, title, message, isCancelable)).Task.Unwrap();

        var window = FindWindow(context);

        return Task.FromResult(window is not null
            ? window.ShowProgressDialog(title, message, isCancelable)
            : new ProgressDialogController(null, null));
    }

    /// <summary>
    /// Finds the window, whose data context is the specified context.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>The window or <see langword="null"/>.</returns>
    private static MediaLibWindow? FindWindow(object context)
    {
        var windows = System.Windows.Application.Current.Windows.OfType<MediaLibWindow>().ToList();

        return windows.FirstOrDefault(f => ReferenceEquals(f.DataContext, context))
               ?? windows.FirstOrDefault(f => f.IsActive)
               ?? System.Windows.Application.Current.MainWindow as MediaLibWindow;
    }
}


