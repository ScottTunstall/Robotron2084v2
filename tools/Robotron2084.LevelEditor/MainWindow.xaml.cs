using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using Robotron2084.Persistence;

namespace Robotron2084.LevelEditor;

/// <summary>The editor's window: the File menu, a tab for each wave table, and the list of what is wrong with them.</summary>
public partial class MainWindow : Window
{
    private const string EditorTitle = "Robotron Level Editor";

    /// <summary>The most problems the message box lists. All of them are in the list at the bottom of the window.</summary>
    private const int MostProblemsInMessage = 10;

    private readonly WindowsWaveRowClipboard _waveRowClipboard = new();

    /// <summary>The tables on the screen, or null before any are loaded.</summary>
    private WaveTableFolderViewModel? _waveTableFolderViewModel;

    /// <summary>Makes the window, with nothing loaded.</summary>
    public MainWindow()
    {
        InitializeComponent();
    }

    private void LoadTables(object sender, ExecutedRoutedEventArgs e)
    {
        if (!IsLosingChangesAllowed())
            return;

        var openFolderDialog = new OpenFolderDialog { Title = "Load the wave tables: pick the game's Content\\Waves folder" };
        if (openFolderDialog.ShowDialog(this) == true)
            Load(openFolderDialog.FolderName);
    }

    /// <summary>Loads the tables in a folder and shows them, or says why they cannot be loaded and leaves the screen as it is.</summary>
    /// <param name="folderPath">The folder.</param>
    private void Load(string folderPath)
    {
        try
        {
            _waveTableFolderViewModel = WaveTableFolderViewModel.Load(folderPath);
        }
        catch (PersistenceException exception)
        {
            ShowError(exception.Message);
            return;
        }

        TableTabs.Items.Clear();
        foreach (var waveTableViewModel in _waveTableFolderViewModel.WaveTables)
        {
            waveTableViewModel.Changed += (_, _) => ShowState();
            TableTabs.Items.Add(new TabItem { Content = new WaveTableView(waveTableViewModel, _waveRowClipboard, waveRowViewModel => CreateDialog(waveTableViewModel, waveRowViewModel)) });
        }

        TableTabs.SelectedIndex = 0;
        ShowState();
    }

    /// <summary>Makes the dialog for a wave. Each game has one of its own.</summary>
    /// <param name="waveTableViewModel">The table the wave is in.</param>
    /// <param name="waveRowViewModel">The wave.</param>
    private static IWaveDialog CreateDialog(WaveTableViewModel waveTableViewModel, WaveRowViewModel waveRowViewModel)
    {
        if (waveTableViewModel is ClassicWaveTableViewModel)
            return new ClassicWaveDialog(waveRowViewModel);

        return new ExtendedWaveDialog(waveRowViewModel);
    }

    private void FindWhetherTablesAreLoaded(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = _waveTableFolderViewModel is not null;
    }

    private void SaveTables(object sender, ExecutedRoutedEventArgs e)
    {
        if (_waveTableFolderViewModel is null)
            return;

        FinishEditing();
        var problems = _waveTableFolderViewModel.GetProblems();
        if (problems.Count > 0)
        {
            ShowError(GetRefusal(problems));
            return;
        }

        try
        {
            _waveTableFolderViewModel.Save();
        }
        catch (PersistenceException exception)
        {
            ShowError(exception.Message);
        }
    }

    private void AskBeforeClosing(object? sender, CancelEventArgs e)
    {
        e.Cancel = !IsLosingChangesAllowed();
    }

    /// <summary>Asks whether to go on when there are changes that have not been saved.</summary>
    /// <returns>True when there are none, or the answer is yes.</returns>
    private bool IsLosingChangesAllowed()
    {
        FinishEditing();
        if (_waveTableFolderViewModel?.HasUnsavedChanges() != true)
            return true;

        return MessageBox.Show(this, "Your changes have not been saved. Lose them?", EditorTitle, MessageBoxButton.YesNo,
            MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    /// <summary>Takes what is in any cell being typed in, so that it is not left out.</summary>
    private void FinishEditing()
    {
        foreach (var waveTableView in TableTabs.Items.Cast<TabItem>().Select(tabItem => tabItem.Content).OfType<WaveTableView>())
            waveTableView.FinishEditing();
    }

    /// <summary>Shows which tables have changed, and what is wrong with them.</summary>
    private void ShowState()
    {
        if (_waveTableFolderViewModel is null)
            return;

        for (var i = 0; i < TableTabs.Items.Count; i++)
        {
            var waveTableViewModel = _waveTableFolderViewModel.WaveTables[i];
            ((TabItem)TableTabs.Items[i]).Header = waveTableViewModel.HasUnsavedChanges ? $"{waveTableViewModel.Title} *" : waveTableViewModel.Title;
        }

        var problems = _waveTableFolderViewModel.GetProblems();
        ProblemList.ItemsSource = problems;
        ProblemList.Visibility = problems.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        StatusText.Text = problems.Count > 0
            ? $"Nothing can be saved until this is put right. Problems: {problems.Count}"
            : _waveTableFolderViewModel.FolderPath;
    }

    private static string GetRefusal(IReadOnlyList<string> problems)
    {
        var lines = problems.Take(MostProblemsInMessage).ToList();
        if (problems.Count > MostProblemsInMessage)
            lines.Add($"... and {problems.Count - MostProblemsInMessage} more.");

        return $"Nothing can be saved until this is put right:{Environment.NewLine}{Environment.NewLine}{string.Join(Environment.NewLine, lines)}";
    }

    private void ShowError(string message)
    {
        MessageBox.Show(this, message, EditorTitle, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
