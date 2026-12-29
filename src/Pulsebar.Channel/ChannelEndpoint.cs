using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Pulsebar.Channel;

internal sealed record ChannelEndpoint(string Name, SecurityIdentifier Owner)
{
    public const int MaximumConnections = 4;

    private const int ReservedInstances = 1;

    public static ChannelEndpoint SensorService { get; } = new(
        "pulsebar-sensors",
        new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null));

    public NamedPipeServerStream CreateInstance(bool isFirst)
    {
        return NamedPipeServerStreamAcl.Create(
            Name,
            PipeDirection.InOut,
            MaximumConnections + ReservedInstances,
            PipeTransmissionMode.Message,
            PipeOptions.Asynchronous | (isFirst ? PipeOptions.FirstPipeInstance : PipeOptions.None),
            TemperatureMessage.Request.Length,
            TemperatureMessage.ResponseLength,
            CreateSecurity());
    }

    public NamedPipeClientStream CreateClient()
    {
        return new NamedPipeClientStream(
            ".",
            Name,
            PipeAccessRights.ReadWrite,
            PipeOptions.Asynchronous,
            TokenImpersonationLevel.Anonymous,
            HandleInheritability.None);
    }

    public bool IsOwnedByServer(NamedPipeClientStream connection)
    {
        return Owner.Equals(connection.GetAccessControl().GetOwner(typeof(SecurityIdentifier)));
    }

    internal PipeSecurity CreateSecurity()
    {
        var network = new SecurityIdentifier(WellKnownSidType.NetworkSid, null);
        var interactive = new SecurityIdentifier(WellKnownSidType.InteractiveSid, null);
        var security = new PipeSecurity();

        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.SetOwner(Owner);
        security.AddAccessRule(new PipeAccessRule(network, PipeAccessRights.FullControl, AccessControlType.Deny));
        security.AddAccessRule(new PipeAccessRule(Owner, PipeAccessRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(interactive, PipeAccessRights.ReadWrite, AccessControlType.Allow));

        return security;
    }
}
