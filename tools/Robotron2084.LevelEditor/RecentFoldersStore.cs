using System.IO;
using System.Text;
using System.Text.Json;
using Robotron2084.Persistence;

namespace Robotron2084.LevelEditor;

/// <summary>Keeps the list of recent folders in the editor's settings file.</summary>
/// <remarks>
///     The file does not have to be there. One that is there but cannot be read is never written over (ERR-1), so it can be put right by hand.
/// </remarks>
/// <param name="filePath">The settings file.</param>
public sealed class RecentFoldersStore(string filePath) : IRecentFoldersStore
{
    /// <summary>The settings file of whoever is using the editor. It is in the same folder as the game's own settings.</summary>
    public static readonly string DefaultFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Robotron2084", "LevelEditorSettings.json");

    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    /// <inheritdoc />
    public RecentFolders Load()
    {
        if (!File.Exists(filePath))
            return RecentFolders.Empty;

        try
        {
            var savedEditorSettings = JsonSerializer.Deserialize<SavedEditorSettings>(File.ReadAllText(filePath), SerializerOptions);
            return new RecentFolders(savedEditorSettings?.RecentFolders ?? []);
        }
        catch (JsonException exception)
        {
            throw new PersistenceException($"The level editor's settings file {filePath} is damaged. Correct it or delete it. {exception.Message}", exception);
        }
        catch (IOException exception)
        {
            throw new PersistenceException($"The level editor's settings file {filePath} could not be read: {exception.Message}", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new PersistenceException($"The level editor's settings file {filePath} could not be opened: {exception.Message}", exception);
        }
    }

    /// <inheritdoc />
    public void Save(RecentFolders recentFolders)
    {
        var text = JsonSerializer.Serialize(new SavedEditorSettings(recentFolders.FolderPaths), SerializerOptions) + Environment.NewLine;
        AtomicFile.WriteAllText(filePath, text, new UTF8Encoding(false));
    }
}
