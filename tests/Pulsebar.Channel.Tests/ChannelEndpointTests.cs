using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Pulsebar.Channel.Tests;

public class ChannelEndpointTests
{
    private const PipeAccessRights AllowedToTheUser = PipeAccessRights.ReadWrite | PipeAccessRights.Synchronize;

    [Fact]
    public void OnlyTheServiceAndTheInteractiveUserHaveAccess()
    {
        var security = ChannelEndpoint.SensorService.CreateSecurity();
        var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier))
            .Cast<PipeAccessRule>()
            .Select(rule => (rule.IdentityReference.Value, rule.AccessControlType, rule.PipeAccessRights));

        Assert.Equal(
            new HashSet<(string, AccessControlType, PipeAccessRights)>
            {
                ("S-1-5-2", AccessControlType.Deny, PipeAccessRights.FullControl),
                ("S-1-5-18", AccessControlType.Allow, PipeAccessRights.FullControl),
                ("S-1-5-4", AccessControlType.Allow, AllowedToTheUser),
            },
            rules.ToHashSet());
        Assert.Equal("S-1-5-18", security.GetOwner(typeof(SecurityIdentifier))!.Value);
        Assert.True(security.AreAccessRulesProtected);
    }
}
