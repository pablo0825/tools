using InstallToolbox.Core;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class AppInfoTests
{
    [TestMethod]
    public void Version_HasThreeParts()
    {
        Assert.AreEqual(3, AppInfo.Version.Split('.').Length);
    }
}
