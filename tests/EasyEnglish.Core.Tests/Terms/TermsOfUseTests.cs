using System.Globalization;
using System.Text.RegularExpressions;

using EasyEnglish.Core.Terms;

namespace EasyEnglish.Core.Tests.Terms;

[TestClass]
public sealed partial class TermsOfUseTests
{
    private const string SolutionFile = "EasyEnglish.slnx";
    private const string TermsFile = "TERMS.md";
    private const string DateFormat = "dd/MM/yyyy";

    [TestMethod]
    public void IsAccepted_NeverAgreed_IsFalse() => Assert.IsFalse(TermsOfUse.IsAccepted(null));

    [TestMethod]
    public void IsAccepted_AgreedToAnOlderVersion_IsFalse() =>
        Assert.IsFalse(TermsOfUse.IsAccepted(TermsOfUse.CurrentVersion.AddDays(-1)));

    [TestMethod]
    public void IsAccepted_AgreedToTheCurrentVersion_IsTrue() => Assert.IsTrue(TermsOfUse.IsAccepted(TermsOfUse.CurrentVersion));

    [TestMethod]
    public void CurrentVersion_MatchesTheEffectiveDateInTermsFile()
    {
        string terms = File.ReadAllText(Path.Combine(RepositoryRoot(), TermsFile));

        Match match = EffectiveDate().Match(terms);

        Assert.IsTrue(match.Success, "TERMS.md has no effective date line.");
        Assert.AreEqual(TermsOfUse.CurrentVersion, DateOnly.ParseExact(match.Groups[1].Value, DateFormat, CultureInfo.InvariantCulture));
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, SolutionFile)))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }

    [GeneratedRegex(@"Có hiệu lực từ ngày (\d{2}/\d{2}/\d{4})")]
    private static partial Regex EffectiveDate();
}