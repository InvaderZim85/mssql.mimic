using MsSql.Mimic.Ui.Theme;
using MsSql.Mimic.Ui.ViewModel;

namespace MsSql.Mimic.Ui.View;

/// <summary>
/// Interaction logic for UpdateWindow.xaml
/// </summary>
public partial class UpdateWindow : MediaLibWindow
{
    /// <summary>
    /// Creates a new instance of the <see cref="UpdateWindow"/>.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    public UpdateWindow(UpdateWindowViewModel viewModel)
    {
        InitializeComponent();

        DataContext = viewModel;
        ViewModel = viewModel;

        viewModel.CloseRequested += (_, _) => Close();

        // Closing the window (X / Alt+F4) cancels a running download
        Closing += (_, _) => viewModel.CancelPendingDownload();
    }

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public UpdateWindowViewModel ViewModel { get; }
}
