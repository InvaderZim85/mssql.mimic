using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;

using MsSql.Mimic.Ui.Theme;
using MsSql.Mimic.Ui.ViewModel;

using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Xml;

namespace MsSql.Mimic.Ui.View;

/// <summary>
/// Represents the main application window for the SQL mimic user interface.
/// </summary>
/// <remarks>
/// Initializes the window components, assigns the main view model as the data context,
/// performs window-specific editor setup after loading, and starts asynchronous view-model
/// initialization after the window content has been rendered.
/// </remarks>
public partial class MainWindow : MediaLibWindow
{
    /// <summary>
    /// Represents the main application window that initializes the user interface, binds the main view model, and starts window-specific setup when loaded.
    /// </summary>
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();

        DataContext = viewModel;

        Loaded += (_, _) => InitTextEditor();
        ContentRendered += async (_, _) =>
        {
            await viewModel.InitViewModelAsync();
            await viewModel.CheckForUpdatesOnStartupAsync();
        };

        // Only one flyout at a time
        ToggleButtonStats.Checked += (_, _) => ToggleButtonInfo.IsChecked = false;
        ToggleButtonInfo.Checked += (_, _) => ToggleButtonStats.IsChecked = false;
    }

    /// <summary>
    /// Closes the "About" flyout before the export / import window is shown.
    /// </summary>
    /// <param name="sender">The button.</param>
    /// <param name="e">The event arguments.</param>
    private void OnSettingsTransferClick(object sender, RoutedEventArgs e)
    {
        ToggleButtonInfo.IsChecked = false;
    }

    /// <summary>
    /// Initializes the text editor's visual styling (MediaLib theme), including background, foreground, line number, link text, selection and caret colors.
    /// </summary>
    private void InitTextEditor()
    {
        TextEditor.Background = Brushes.Transparent;
        TextEditor.Foreground = GetThemeBrush("Brush.Text", GetColor(0xE4, 0xEB, 0xF3));
        TextEditor.LineNumbersForeground = GetThemeBrush("Brush.Dim", GetColor(0x4D, 0x5D, 0x70));
        TextEditor.TextArea.TextView.LinkTextForegroundBrush = GetThemeBrush("Brush.Blue", GetColor(0x47, 0xB5, 0xFF));
        TextEditor.TextArea.Caret.CaretBrush = GetThemeBrush("Brush.Accent", GetColor(0xFF, 0x5A, 0x2C));
        TextEditor.TextArea.SelectionBrush = new SolidColorBrush(Color.FromArgb(0x55, 0xFF, 0x5A, 0x2C));
        TextEditor.TextArea.SelectionBorder = null;
        TextEditor.TextArea.SelectionForeground = null;
        
        // Load the scheme
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Assets", "VsCodeDark.xshd"));
        using var reader = new XmlTextReader(stream);

        TextEditor.SyntaxHighlighting = HighlightingLoader.Load(reader, HighlightingManager.Instance);
    }

    /// <summary>
    /// Gets a brush of the theme.
    /// </summary>
    /// <param name="key">The resource key.</param>
    /// <param name="fallback">The fallback, if the resource doesn't exist.</param>
    /// <returns>The brush.</returns>
    private Brush GetThemeBrush(string key, Brush fallback)
    {
        return TryFindResource(key) as Brush ?? fallback;
    }

    /// <summary>
    /// Creates a solid color brush from the specified RGB color components.
    /// </summary>
    /// <param name="r">The red color component.</param>
    /// <param name="g">The green color component.</param>
    /// <param name="b">The blue color component.</param>
    /// <returns>A solid color brush initialized with the specified RGB color.</returns>
    private static SolidColorBrush GetColor(byte r, byte g, byte b)
    {
        return new SolidColorBrush(Color.FromRgb(r, g, b));
    }
}