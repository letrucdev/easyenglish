using EasyEnglish.Core.Capture;

namespace EasyEnglish.Core.Tests.Capture;

[TestClass]
public sealed class ProcessRulesTests
{
    private static readonly string[] PrivateApps = ["Outlook"];
    private static readonly string[] ExcludedApps = ["Teams"];

    [TestMethod]
    [DataRow(null)]
    [DataRow("Outlook")]
    [DataRow("OUTLOOK.EXE")]
    public void IsPrivate_UnknownOrListedApp_IsTrue(string? process)
    {
        Assert.IsTrue(ProcessRules.IsPrivate(process, PrivateApps));
    }

    [TestMethod]
    public void IsExcluded_PasswordManagerOrListedApp_IsTrue()
    {
        Assert.IsTrue(ProcessRules.IsExcluded("KeePassXC.exe", ExcludedApps));
        Assert.IsTrue(ProcessRules.IsExcluded("teams", ExcludedApps));
        Assert.IsFalse(ProcessRules.IsExcluded("WINWORD", ExcludedApps));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("Outlook.exe")]
    [DataRow("Teams")]
    [DataRow("WindowsTerminal")]
    public void MayUseClipboard_PrivateExcludedUnknownOrTerminal_IsFalse(string? process)
    {
        Assert.IsFalse(ProcessRules.MayUseClipboard(process, PrivateApps, ExcludedApps));
    }

    [TestMethod]
    public void MayUseClipboard_OrdinaryApp_IsTrue()
    {
        Assert.IsTrue(ProcessRules.MayUseClipboard("WINWORD.EXE", PrivateApps, ExcludedApps));
    }

    [TestMethod]
    public void AnyFromPrivateApp_OneSentenceFromAPrivateOrUnknownApp_IsTrue()
    {
        Assert.IsTrue(ProcessRules.AnyFromPrivateApp(["msedge", null, "outlook.exe"], PrivateApps));
        Assert.IsFalse(ProcessRules.AnyFromPrivateApp(["msedge", "winword"], PrivateApps));
        Assert.IsTrue(ProcessRules.AnyFromPrivateApp(["msedge", null], PrivateApps));
    }
}