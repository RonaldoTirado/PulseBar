namespace Pulsebar.Sensors.Tests;

public class FreshSensorsTests
{
    [Fact]
    public void ARenewedValueIsReturnedEvenIfItDoesNotChange()
    {
        var driver = new FakeDriver { NextValue = 30 };

        Assert.Equal(30, Assert.Single(FreshSensors.Read(driver)).Value);
        Assert.Equal(30, Assert.Single(FreshSensors.Read(driver)).Value);
    }

    [Fact]
    public void AValueThatTheDriverDidNotRenewIsDiscarded()
    {
        var driver = new FakeDriver { NextValue = 30 };
        FreshSensors.Read(driver);

        driver.NextValue = null;

        Assert.Null(Assert.Single(FreshSensors.Read(driver)).Value);
    }

    [Fact]
    public void AValueIsReturnedAgainWhenTheDriverRecovers()
    {
        var driver = new FakeDriver { NextValue = 30 };
        FreshSensors.Read(driver);
        driver.NextValue = null;
        FreshSensors.Read(driver);

        driver.NextValue = 45;

        Assert.Equal(45, Assert.Single(FreshSensors.Read(driver)).Value);
    }
}
