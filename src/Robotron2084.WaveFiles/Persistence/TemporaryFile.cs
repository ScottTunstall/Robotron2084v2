namespace Robotron2084.Persistence;

/// <summary>A file that is only there while another one is being saved.</summary>
internal static class TemporaryFile
{
    /// <summary>The ending of the name of the file that new contents are written to, beside the file they are for.</summary>
    public const string NewContentEnding = ".tmp";

    /// <summary>Writes the file and has the system put it on the disk before returning.</summary>
    /// <param name="path">The file.</param>
    /// <param name="bytes">What to put in it.</param>
    /// <exception cref="IOException">It could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">It may not be written.</exception>
    public static void Write(string path, ReadOnlySpan<byte> bytes)
    {
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
        stream.Flush(true);
    }

    /// <summary>Deletes the file, if it is there. If it cannot be deleted it is left, as the next save writes over it.</summary>
    /// <param name="path">The file.</param>
    public static void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Left where it is: the next save writes over it.
        }
        catch (UnauthorizedAccessException)
        {
            // Left where it is: the next save writes over it.
        }
    }
}
