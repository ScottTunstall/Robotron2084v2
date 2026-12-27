using Robotron2084.Persistence.Models;

namespace Robotron2084.Persistence;

/// <summary>Writes several files that belong together, so that either all of them are saved or none are.</summary>
/// <remarks>
///     Everything is written beside the real files first, with a copy of what was in them, so most failures come before any file has
///     been touched. If a file then cannot be replaced, the ones before it are put back. A power cut between two of the replacements is
///     the one thing that can leave some files new and some old: the copies, whose names end in <c>.before-save</c>, are then still there.
/// </remarks>
public static class AtomicFileSet
{
    /// <summary>Writes the files. The folder of each is made when it is not there.</summary>
    /// <param name="fileContents">The files and what to put in them.</param>
    /// <exception cref="PersistenceException">A file could not be written. The message says so if any could not be put back as it was.</exception>
    public static void WriteAll(IEnumerable<FileContent> fileContents)
    {
        var fileReplacements = fileContents.Select(fileContent => new FileReplacement(fileContent)).ToArray();
        var isSaved = false;
        try
        {
            ReplaceAll(fileReplacements);
            isSaved = true;
        }
        catch (PersistenceException exception)
        {
            PutBackAll(fileReplacements, exception);
            throw new PersistenceException($"{exception.Message}{Environment.NewLine}Nothing was saved, and every file is as it was.", exception);
        }
        finally
        {
            foreach (var fileReplacement in fileReplacements)
                fileReplacement.DeleteTemporaryFiles(!isSaved);
        }
    }

    private static void ReplaceAll(FileReplacement[] fileReplacements)
    {
        foreach (var fileReplacement in fileReplacements)
            fileReplacement.Prepare();

        foreach (var fileReplacement in fileReplacements)
            fileReplacement.Replace();
    }

    /// <summary>Puts back every file that was replaced. One that cannot be does not stop the others.</summary>
    /// <param name="fileReplacements">The files.</param>
    /// <param name="saveException">Why they were not all saved.</param>
    /// <exception cref="PersistenceException">Some could not be put back. The message says which, after the reason the files were not saved.</exception>
    private static void PutBackAll(FileReplacement[] fileReplacements, PersistenceException saveException)
    {
        List<string> messages = [saveException.Message];
        foreach (var fileReplacement in fileReplacements)
        {
            try
            {
                fileReplacement.PutBack();
            }
            catch (PersistenceException exception)
            {
                messages.Add(exception.Message);
            }
        }

        if (messages.Count > 1)
            throw new PersistenceException(string.Join(Environment.NewLine, messages), saveException);
    }
}
