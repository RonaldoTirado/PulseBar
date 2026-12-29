namespace Pulsebar.SensorService.Tests;

public class ProcessPrivilegesTests
{
    [Fact]
    public void OnlyTheNeededPrivilegeRemains()
    {
        Assert.True(ProcessPrivileges.ReadCurrent().Count > 1);

        ProcessPrivileges.RemoveUnneeded();
        ProcessPrivileges.RemoveUnneeded();

        Assert.Equal([ProcessPrivileges.FindNeededPrivilege()], ProcessPrivileges.ReadCurrent());
    }
}
