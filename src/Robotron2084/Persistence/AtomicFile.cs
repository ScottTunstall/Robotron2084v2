using System.Text;

namespace Robotron2084.Persistence;

/// <summary>Writes a saved file so that it is never left half written: the old file stays until the new one is complete.</summary>
public static class AtomicFile
{
    /// <summary>The ending of the name of the file the new text is written to first.</summary>
    private const string TemporaryFileEnding = ".tmp";

    /// <summary>
    ///     Writes text to a file. It is written to a file beside it first, and that file then takes the place of the old one,
    ///     so a crash or a power cut part way through leaves the old file as it was.
    /// </summary>
    /// <param name="path">The file to write. Its folder is made when it is not there.</param>
    /// <param name="text">The text.</param>
    /// <param name="encoding">How the text is turned into bytes.</param>
    /// <exception cref="PersistenceException">The file could not be written.</exception>
    public static void WriteAllText(string path, string text, Encoding encoding)
    {
        var temporaryPath = path + TemporaryFileEnding;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            WriteAndFlush(temporaryPath, text, encoding);
            File.Move(temporaryPath, path, true);
        }
        catch (IOException exception)
        {
            throw new PersistenceException($"The file {path} could not be saved: {exception.Message}", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new PersistenceException($"The file {path} could not be opened for saving: {exception.Message}", exception);
        }
        finally
        {
            DeleteLeftoverFile(temporaryPath);
        }
    }

    /// <summary>
    ///     Deletes the file written beside the real one, if a failed save left it there. If it cannot be deleted it is left,
    ///     as the next save writes over it.
    /// </summary>
    /// <param name="temporaryPath">The file written beside the real one.</param>
    private static void DeleteLeftoverFile(string temporaryPath)
    {
        try
        {
            File.Delete(temporaryPath);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Writes the text to a file and has the system put it on the disk before returning.</summary>
    /// <param name="path">The file to write.</param>
    /// <param name="text">The text.</param>
    /// <param name="encoding">How the text is turned into bytes.</param>
    private static void WriteAndFlush(string path, string text, Encoding encoding)
    {
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        var preamble = encoding.GetPreamble();
        stream.Write(preamble, 0, preamble.Length);
        var bytes = encoding.GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(true);
    }
}
