using System.Windows;

namespace Robotron2084.LevelEditor;

/// <summary>A dialog that changes the values of one wave.</summary>
public interface IWaveDialog
{
    /// <summary>The window the dialog is in front of.</summary>
    Window Owner { get; set; }

    /// <summary>Says whether a value can be changed in the dialog.</summary>
    /// <param name="parameterName">The value's name in the file.</param>
    bool HasValue(string parameterName);

    /// <summary>Makes a value the one the dialog starts on.</summary>
    /// <param name="parameterName">The value's name in the file. The dialog must have it (<see cref="HasValue" />).</param>
    void SelectValue(string parameterName);

    /// <summary>Shows the dialog and waits for it to be closed. The wave is only changed if the changes are kept.</summary>
    /// <returns>True when the changes were kept.</returns>
    bool? ShowDialog();

    /// <summary>Closes the dialog. One that is made and not shown has to be closed too.</summary>
    void Close();
}
