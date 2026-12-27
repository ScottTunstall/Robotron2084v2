using System.Windows;

namespace Robotron2084.LevelEditor;

/// <summary>Asks what to do about files that another program has changed since they were loaded.</summary>
public partial class OutsideChangesDialog : Window
{
    /// <summary>Makes the dialog.</summary>
    /// <param name="filePaths">The files that were changed.</param>
    public OutsideChangesDialog(IReadOnlyList<string> filePaths)
    {
        InitializeComponent();
        FileList.ItemsSource = filePaths;
    }

    /// <summary>What was chosen. It is to do nothing until one of the other buttons is pressed.</summary>
    public OutsideChangesAnswer Answer { get; private set; } = OutsideChangesAnswer.Cancel;

    private void ChooseReload(object sender, RoutedEventArgs e)
    {
        CloseWith(OutsideChangesAnswer.Reload);
    }

    private void ChooseOverwrite(object sender, RoutedEventArgs e)
    {
        CloseWith(OutsideChangesAnswer.Overwrite);
    }

    private void CloseWith(OutsideChangesAnswer answer)
    {
        Answer = answer;
        DialogResult = true;
    }
}
