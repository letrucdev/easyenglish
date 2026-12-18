using EasyEnglish.Core.Review;

namespace EasyEnglish.Core.Tests.Review;

[TestClass]
public sealed class SpokenAnswerCheckerTests
{
    [TestMethod]
    public void Check_AlternateMatchesExactly_IsChosenOverTheBestGuess()
    {
        SpokenCheck? spoken = SpokenAnswerChecker.Check("take off", ["Take of.", "Take off."]);

        Assert.AreEqual("Take off.", spoken?.Heard);
        Assert.IsTrue(spoken?.Check.IsExact);
    }

    [TestMethod]
    public void Check_NoAlternateMatches_KeepsTheClosest()
    {
        SpokenCheck? spoken = SpokenAnswerChecker.Check("resilient", ["brilliant", "resilience"]);

        Assert.AreEqual("resilience", spoken?.Heard);
        Assert.IsFalse(spoken?.Check.IsExact);
    }

    [TestMethod]
    public void Check_NothingHeard_IsNull() => Assert.IsNull(SpokenAnswerChecker.Check("take off", ["", "  "]));
}