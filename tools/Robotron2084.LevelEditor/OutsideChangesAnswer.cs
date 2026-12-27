namespace Robotron2084.LevelEditor;

/// <summary>What to do about files that another program has changed.</summary>
public enum OutsideChangesAnswer
{
    /// <summary>Do nothing. Nothing is saved, and nothing is lost.</summary>
    Cancel,

    /// <summary>Load the files again, and lose the changes made in the editor.</summary>
    Reload,

    /// <summary>Save over the files, and lose the changes the other program made.</summary>
    Overwrite
}
