using MsSql.Mimic.Ui.Theme;
using MsSql.Mimic.Ui.ViewModel;

namespace MsSql.Mimic.Ui.View;

/// <summary>
/// Interaction logic for SettingsExportWindow.xaml
/// </summary>
public partial class SettingsExportWindow : MediaLibWindow
{
    /// <summary>
    /// Creates a new instance of the <see cref="SettingsExportWindow"/>.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    public SettingsExportWindow(SettingsExportWindowViewModel viewModel)
    {
        InitializeComponent();

        DataContext = viewModel;
        ViewModel = viewModel;

        Loaded += async (_, _) => await viewModel.InitAsync();

        viewModel.CloseRequested += (_, _) => Close();
    }

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public SettingsExportWindowViewModel ViewModel { get; }
}
