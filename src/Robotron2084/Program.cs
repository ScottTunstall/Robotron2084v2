using Robotron2084;
using Robotron2084.Persistence;
using Robotron2084.Platform;
using Robotron2084.Startup;
using Robotron2084.Startup.Models;
using Robotron2084.Waves;

DirectStart? directStart;
try
{
    directStart = DirectStartCommandLine.Parse(args);
}
catch (FormatException formatException)
{
    ReportBadOptions(formatException);
    return 2;
}

try
{
    var waveTableFaults = WaveTableFolder.Default.GetFaults();
    if (waveTableFaults.Count > 0)
    {
        if (!NativeMessageBox.IsAnsweredYes(RevertWaveTablesQuestion.GetText(waveTableFaults)))
            return 0;

        WaveTableFolder.Default.Revert(waveTableFaults);
    }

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

// Not a message box: whatever started the program with options may have nobody there to close it.
static void ReportBadOptions(FormatException formatException)
{
    Console.Error.WriteLine(formatException.Message);
}
