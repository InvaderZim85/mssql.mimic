using MsSql.Mimic.Ui.Enums;
using MsSql.Mimic.Ui.Theme;
using MsSql.Mimic.Ui.ViewModel;

using System.Windows;

namespace MsSql.Mimic.Ui.View;

/// <summary>
/// Interaction logic for SettingsImportWindow.xaml
/// </summary>
public partial class SettingsImportWindow : MediaLibWindow
{
    /// <summary>
    /// Creates a new instance of the <see cref="SettingsImportWindow"/>.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    public SettingsImportWindow(SettingsImportWindowViewModel viewModel)
    {
        InitializeComponent();

        DataContext = viewModel;
        ViewModel = viewModel;

        Loaded += async (_, _) => await viewModel.InitAsync();

        viewModel.CloseRequested += (_, _) => Close();

        // Drag and drop of a settings file (only before the import was executed)
        PreviewDragOver += OnPreviewDragOver;
        Drop += async (_, e) =>
        {
            if (ViewModel.Step == SettingsTransferStep.Completed)
                return;

            var file = SettingsImportWindowViewModel.GetDroppedFile(e.Data.GetData(DataFormats.FileDrop) as string[]);
            if (file is not null)
                await ViewModel.LoadFileAsync(file);
        };
    }

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public SettingsImportWindowViewModel ViewModel { get; }

    /// <summary>
    /// Allows the drop of exactly one file.
    /// </summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The event arguments.</param>
    private void OnPreviewDragOver(object sender, DragEventArgs e)
    {
        var file = SettingsImportWindowViewModel.GetDroppedFile(e.Data.GetData(DataFormats.FileDrop) as string[]);

        e.Effects = file is not null && ViewModel.Step != SettingsTransferStep.Completed
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }
}
