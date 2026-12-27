using Robotron2084.Persistence.Models;

namespace Robotron2084.Persistence;

/// <summary>Replaces one file of a set (<see cref="AtomicFileSet" />), in steps that can be undone.</summary>
/// <param name="fileContent">The file and what to put in it.</param>
internal sealed class FileReplacement(FileContent fileContent)
{
    /// <summary>The ending of the name of the file that keeps the old contents until the whole set is saved.</summary>
    private const string OldContentEnding = ".before-save";

    private readonly string _newContentPath = fileContent.Path + TemporaryFile.NewContentEnding;
    private readonly string _oldContentPath = fileContent.Path + OldContentEnding;
    private readonly string _path = fileContent.Path;

    /// <summary>Whether there was a file to replace.</summary>
    private bool _hasOldContent;

    /// <summary>Whether the file has its new contents, so that it would have to be put back.</summary>
    private bool _isReplaced;

    /// <summary>Writes the new contents beside the file, and a copy of the old ones. The file itself is not touched.</summary>
    /// <exception cref="PersistenceException">One of them could not be written.</exception>
    public void Prepare()
    {
        DoFileWork(WriteBothContents, $"The file {_path} could not be saved");
    }

    /// <summary>Puts the new contents in place of the file. <see cref="Prepare" /> has to come first.</summary>
    /// <exception cref="PersistenceException">The file could not be replaced. It is as it was.</exception>
    public void Replace()
    {
        DoFileWork(() => File.Move(_newContentPath, _path, true), $"The file {_path} could not be saved");
        _isReplaced = true;
    }

    /// <summary>Puts the file back as it was, if it was replaced.</summary>
    /// <exception cref="PersistenceException">It could not be put back. The copy of the old contents is kept, and the message says where it is.</exception>
    public void PutBack()
    {
        if (!_isReplaced)
            return;

        DoFileWork(PutBackOldContent, $"The file {_path} has been changed and could not be put back as it was. What was in it is in {_oldContentPath}. The reason");
        _isReplaced = false;
    }

    /// <summary>Deletes the files that were written beside the real one.</summary>
    /// <param name="isOldContentNeeded">Whether to keep the old contents if the file still has the new ones, because the set was not saved.</param>
    public void DeleteTemporaryFiles(bool isOldContentNeeded)
    {
        TemporaryFile.Delete(_newContentPath);
        if (!_isReplaced || !isOldContentNeeded)
            TemporaryFile.Delete(_oldContentPath);
    }

    private void WriteBothContents()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        TemporaryFile.Write(_newContentPath, fileContent.Bytes.AsSpan());

        _hasOldContent = File.Exists(_path);
        if (_hasOldContent)
            TemporaryFile.Write(_oldContentPath, File.ReadAllBytes(_path));
    }

    private void PutBackOldContent()
    {
        if (_hasOldContent)
            File.Move(_oldContentPath, _path, true);
        else
            File.Delete(_path);
    }

    /// <summary>Does something with files, and turns a failure into the kind that is shown on the screen.</summary>
    /// <param name="fileWork">What to do.</param>
    /// <param name="failure">What to say when it fails. The system's reason is added to it.</param>
    private static void DoFileWork(Action fileWork, string failure)
    {
        try
        {
            fileWork();
        }
        catch (IOException exception)
        {
            throw new PersistenceException($"{failure}: {exception.Message}", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new PersistenceException($"{failure}: {exception.Message}", exception);
        }
    }
}
