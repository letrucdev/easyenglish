using EasyEnglish.Core.Review;

namespace EasyEnglish.Core.Tests.Review;

[TestClass]
public sealed class AnswerCheckerTests
{
    [TestMethod]
    [DataRow("take off", "Take  off")]
    [DataRow("don't", "don’t")]
    [DataRow("resilient", "resilient.")]
    public void Check_SameAnswerApartFromCaseSpacingQuotesOrEndPunctuation_IsExact(string expected, string typed)
    {
        AnswerCheck check = AnswerChecker.Check(expected, typed);

        Assert.IsTrue(check.IsExact);
        Assert.IsTrue(check.IsClose);
    }

    [TestMethod]
    public void Check_OneMissingLetter_IsCloseAndMarksTheMissingLetter()
    {
        AnswerCheck check = AnswerChecker.Check("resilient", "resilent");

        Assert.IsFalse(check.IsExact);
        Assert.IsTrue(check.IsClose);
        CollectionAssert.AreEqual(
            new[] { new DiffSegment("resil", DiffKind.Same), new DiffSegment("i", DiffKind.Missing), new DiffSegment("ent", DiffKind.Same) },
            check.Segments.ToArray());
    }

    [TestMethod]
    public void Check_ExtraLetters_AreMarkedExtra()
    {
        AnswerCheck check = AnswerChecker.Check("run", "runn");

        CollectionAssert.AreEqual(
            new[] { new DiffSegment("run", DiffKind.Same), new DiffSegment("n", DiffKind.Extra) },
            check.Segments.ToArray());
    }

    [TestMethod]
    public void Check_DifferentWord_IsNotClose()
    {
        AnswerCheck check = AnswerChecker.Check("resilient", "strong");

        Assert.IsFalse(check.IsExact);
        Assert.IsFalse(check.IsClose);
    }

    [TestMethod]
    public void Check_EmptyAnswer_IsNotCloseAndShowsExpectedAsMissing()
    {
        AnswerCheck check = AnswerChecker.Check("take off", "  ");

        Assert.IsFalse(check.IsClose);
        Assert.AreEqual(new DiffSegment("take off", DiffKind.Missing), Assert.ContainsSingle(check.Segments));
    }
}