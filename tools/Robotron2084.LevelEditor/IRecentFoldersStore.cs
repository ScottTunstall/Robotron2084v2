using Robotron2084.Persistence;

namespace Robotron2084.LevelEditor;

/// <summary>Where the list of recent folders is kept while the editor is closed.</summary>
public interface IRecentFoldersStore
{
    /// <summary>Loads the list. It is empty when none has been saved.</summary>
    /// <exception cref="PersistenceException">There is one, but it cannot be read.</exception>
    RecentFolders Load();

    /// <summary>Saves the list, in place of the one saved before.</summary>
    /// <param name="recentFolders">The list.</param>
    /// <exception cref="PersistenceException">It could not be saved.</exception>
    void Save(RecentFolders recentFolders);
}
