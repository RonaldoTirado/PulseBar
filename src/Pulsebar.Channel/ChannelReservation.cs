using System.ComponentModel;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Pulsebar.Channel;

public sealed partial class ChannelReservation : IDisposable
{
    private readonly NamedPipeServerStream _instance;

    private ChannelReservation(ChannelEndpoint endpoint, NamedPipeServerStream instance)
    {
        Endpoint = endpoint;
        _instance = instance;
    }

    internal ChannelEndpoint Endpoint { get; }

    public static ChannelReservation Create()
    {
        return Create(ChannelEndpoint.SensorService);
    }

    public void Dispose()
    {
        _instance.Dispose();
    }

    internal static ChannelReservation Create(ChannelEndpoint endpoint)
    {
        var instance = endpoint.CreateInstance(isFirst: true);

        if (!DisconnectNamedPipe(instance.SafePipeHandle))
        {
            var failure = new Win32Exception();
            instance.Dispose();
            throw failure;
        }

        return new ChannelReservation(endpoint, instance);
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DisconnectNamedPipe(SafePipeHandle instance);
}
