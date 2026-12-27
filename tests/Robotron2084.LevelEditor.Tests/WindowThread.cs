using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace Robotron2084.LevelEditor.Tests;

/// <summary>Runs a test that needs windows. WPF needs a thread of its own kind for them.</summary>
public static class WindowThread
{
    /// <summary>Does something on a new thread, waits for it, and fails as it did.</summary>
    public static void Run(Action action)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                KeyboardOfThread.ReleaseAll();
                action();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }

            Dispatcher.CurrentDispatcher.InvokeShutdown();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        failure?.Throw();
    }
}
