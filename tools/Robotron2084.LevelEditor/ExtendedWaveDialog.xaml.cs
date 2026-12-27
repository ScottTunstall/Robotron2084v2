using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Robotron2084.LevelEditor;

/// <summary>The dialog that changes one wave of an EXTENDED table, with a tab for the wave itself and one for each kind of character.</summary>
/// <remarks>It works on a copy of the wave, so that Cancel leaves the wave as it was.</remarks>
public partial class ExtendedWaveDialog : Window, IWaveDialog
{
    private readonly WaveRowViewModel _editedWaveRowViewModel;
    private readonly WaveRowViewModel _waveRowViewModel;

    /// <summary>Makes the dialog.</summary>
    /// <param name="waveRowViewModel">The wave to change.</param>
    public ExtendedWaveDialog(WaveRowViewModel waveRowViewModel)
    {
        _waveRowViewModel = waveRowViewModel;
        _editedWaveRowViewModel = waveRowViewModel.CreateCopy();
        InitializeComponent();

        Title = $"EXTENDED wave {waveRowViewModel.WaveNumber}";
        DataContext = _editedWaveRowViewModel;
    }

    /// <inheritdoc />
    public bool HasValue(string parameterName)
    {
        return FindName(parameterName) is Control;
    }

    /// <inheritdoc />
    public void SelectValue(string parameterName)
    {
        var control = (Control)FindName(parameterName);
        SelectTab(control);
        FocusManager.SetFocusedElement(this, control);
        if (control is TextBox textBox)
            ContentRendered += (_, _) => textBox.SelectAll();
    }

    /// <summary>Shows the tab that a control is on.</summary>
    /// <param name="control">The control.</param>
    private static void SelectTab(Control control)
    {
        var parent = LogicalTreeHelper.GetParent(control);
        while (parent is not TabItem)
            parent = LogicalTreeHelper.GetParent(parent);

        ((TabItem)parent).IsSelected = true;
    }

    private void KeepChanges(object sender, RoutedEventArgs e)
    {
        _waveRowViewModel.SetTexts(_editedWaveRowViewModel.GetTexts());
        DialogResult = true;
    }
}
