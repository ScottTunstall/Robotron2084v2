namespace Robotron2084.Persistence;

/// <summary>
///     A file the game keeps could not be read or parsed (ERR-1): the message names the
///     file and the cause so the failure is readable. A missing saved file is not an error — a
///     fresh cabinet comes up with its factory values. A missing wave table is, because the game comes with them.
/// </summary>
public sealed class PersistenceException(string message, Exception? innerException = null) : Exception(message, innerException);
