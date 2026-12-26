using Robotron2084;
using Robotron2084.Persistence;
using Robotron2084.Platform;
using Robotron2084.Startup;
using Robotron2084.Startup.Models;

DirectStart? directStart;
try
{
    directStart = DirectStartCommandLine.Parse(args);
}
catch (FormatException formatException)
{
    // Not a message box: whatever started the program with options may have nobody there to close it.
    Console.Error.WriteLine(formatException.Message);
    return 2;
}

try
{
    using var robotronGame = new RobotronGame(directStart);
    robotronGame.Run();
}
catch (PersistenceException persistenceException)
{
    NativeMessageBox.Show(persistenceException.Message);
}
catch (Exception exception)
{
    // Anything else is a failure nobody planned for: leave a note and tell the player, then let it end the game as before.
    CrashLog.Write(exception);
    NativeMessageBox.Show($"Robotron 2084 has stopped because of an unexpected error.{Environment.NewLine}{Environment.NewLine}" +
                          $"{exception.Message}{Environment.NewLine}{Environment.NewLine}Details are in {CrashLog.Path}");
    throw;
}

return 0;
