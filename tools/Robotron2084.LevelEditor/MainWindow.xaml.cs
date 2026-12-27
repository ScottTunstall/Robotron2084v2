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

    private readonly IRecentFoldersStore _recentFoldersStore;
    private readonly WindowsWaveRowClipboard _waveRowClipboard = new();

    /// <summary>The tables on the screen, or null before any are loaded.</summary>
    private WaveTableFolderViewModel? _waveTableFolderViewModel;

    /// <summary>Makes the window, with nothing loaded.</summary>
    /// <param name="recentFoldersStore">Where the list of recent folders is kept.</param>
    public MainWindow(IRecentFoldersStore recentFoldersStore)
    {
        _recentFoldersStore = recentFoldersStore;
        InitializeComponent();
        ResetToDefaultsMenu.SetTables(WaveTableCatalog.PlayableTables);
        ShowRecentFolders();
    }

    private void LoadTables(object sender, ExecutedRoutedEventArgs e)
    {
        if (!IsLosingChangesAllowed())
            return;

        var openFolderDialog = new OpenFolderDialog { Title = "Load the wave tables: pick the game's Content\\Waves folder" };
        if (openFolderDialog.ShowDialog(this) == true)
            Load(openFolderDialog.FolderName);
    }

    private void LoadRecentFolder(object? sender, string folderPath)
    {
        if (IsLosingChangesAllowed())
            Load(folderPath);
    }

    /// <summary>Loads the tables in a folder and shows them, or says why they cannot be loaded and leaves the screen as it is.</summary>
    /// <param name="folderPath">The folder.</param>
    private void Load(string folderPath)
    {
        try
        {
            _waveTableFolderViewModel = WaveTableFolderViewModel.Load(folderPath, WaveTableCatalog.PlayableTables, new WaveTableRepository());
        }
        catch (PersistenceException exception)
        {
            ShowError(exception.Message);
            return;
        }

        TableTabs.Items.Clear();
        foreach (var waveTableViewModel in _waveTableFolderViewModel.WaveTables)
            TableTabs.Items.Add(new TabItem { Content = CreateView(waveTableViewModel) });

        TableTabs.SelectedIndex = 0;
        ResetToDefaultsMenu.IsEnabled = true;
        ShowState();
        RememberFolder(_waveTableFolderViewModel.FolderPath);
    }

    private WaveTableView CreateView(WaveTableViewModel waveTableViewModel)
    {
        waveTableViewModel.Changed += (_, _) => ShowState();
        return new WaveTableView(waveTableViewModel, _waveRowClipboard, waveTableViewModel.CreateDialog);
    }

    /// <summary>Puts a folder at the top of the recent ones, or says at the bottom of the window why it cannot. The folder is loaded all the same.</summary>
    /// <remarks>The list is read again first, because another editor may have added to it.</remarks>
    /// <param name="folderPath">The folder.</param>
    private void RememberFolder(string folderPath)
    {
        try
        {
            var recentFolders = _recentFoldersStore.Load().CreateWithFirst(folderPath);
            RecentFoldersMenu.SetFolders(recentFolders);
            _recentFoldersStore.Save(recentFolders);
        }
        catch (PersistenceException exception)
        {
            StatusText.Text = exception.Message;
        }
    }

    /// <summary>Shows the recent folders in the menu, or says at the bottom of the window why it cannot.</summary>
    private void ShowRecentFolders()
    {
        try
        {
            RecentFoldersMenu.SetFolders(_recentFoldersStore.Load());
        }
        catch (PersistenceException exception)
        {
            StatusText.Text = exception.Message;
        }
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
            Save(_waveTableFolderViewModel);
        }
        catch (PersistenceException exception)
        {
            ShowError(exception.Message);
        }
    }

    /// <summary>Saves the tables. If another program has changed the files, it asks what to do first.</summary>
    /// <param name="waveTableFolderViewModel">The tables. Nothing is wrong with them.</param>
    /// <exception cref="PersistenceException">The files could not be read or written.</exception>
    private void Save(WaveTableFolderViewModel waveTableFolderViewModel)
    {
        var changedPaths = waveTableFolderViewModel.GetPathsChangedOutside();
        if (changedPaths.Count == 0)
        {
            waveTableFolderViewModel.Save();
            return;
        }

        var outsideChangesDialog = new OutsideChangesDialog(changedPaths) { Owner = this };
        outsideChangesDialog.ShowDialog();
        switch (outsideChangesDialog.Answer)
        {
            case OutsideChangesAnswer.Reload:
                Load(waveTableFolderViewModel.FolderPath);
                break;
            case OutsideChangesAnswer.Overwrite:
                waveTableFolderViewModel.AcceptOutsideChanges();
                waveTableFolderViewModel.Save();
                break;
        }
    }

    /// <summary>Asks first, then puts tables back to the waves they come with and saves them.</summary>
    /// <param name="sender">The menu. It is not used.</param>
    /// <param name="waveTableReset">The tables that were picked.</param>
    private void ResetToDefaults(object? sender, WaveTableReset waveTableReset)
    {
        if (_waveTableFolderViewModel is null)
            return;

        var answer = MessageBox.Show(this, waveTableReset.GetQuestion(_waveTableFolderViewModel.FolderPath), EditorTitle, MessageBoxButton.YesNo,
            MessageBoxImage.Warning, MessageBoxResult.No);
        if (answer == MessageBoxResult.Yes)
            Reset(_waveTableFolderViewModel, waveTableReset);
    }

    /// <summary>Puts tables back to the waves they come with and shows them, or says why it cannot and leaves the screen as it is.</summary>
    private void Reset(WaveTableFolderViewModel waveTableFolderViewModel, WaveTableReset waveTableReset)
    {
        FinishEditing();
        var tablesBefore = waveTableFolderViewModel.WaveTables;
        try
        {
            waveTableFolderViewModel.ResetToDefaults(waveTableReset.WaveTableDefinitions);
        }
        catch (PersistenceException exception)
        {
            ShowError(exception.Message);
        }

        for (var i = 0; i < tablesBefore.Length; i++)
        {
            if (waveTableFolderViewModel.WaveTables[i] != tablesBefore[i])
                ((TabItem)TableTabs.Items[i]).Content = CreateView(waveTableFolderViewModel.WaveTables[i]);
        }

        ShowState();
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
