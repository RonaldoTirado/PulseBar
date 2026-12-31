using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace Pulsebar.Bar.Tests;

internal static class StaThread
{
    private static readonly Lock OneAtATime = new();

    public static T Run<T>(Func<T> action)
    {
        T result = default!;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);

        lock (OneAtATime)
        {
            thread.Start();
            thread.Join();
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Throw(failure);
        }

        return result;
    }
}
