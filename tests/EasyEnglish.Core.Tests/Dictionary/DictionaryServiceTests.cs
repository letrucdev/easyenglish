using EasyEnglish.Core.Dictionary;

namespace EasyEnglish.Core.Tests.Dictionary;

[TestClass]
public sealed class DictionaryServiceTests
{
    private static readonly string[] TakeParts = ["Danh từ", "Ngoại động từ"];
    private static readonly string[] TakeVerbSenses = ["Cầm, nắm, giữ", "Lấy"];
    private static readonly string[] SentenceWords =
        ["took=take:Cầm, nắm, giữ", "checks=check:Sự kiểm tra", "carried out=carry out:Thực hiện", "study=study:Sự học tập"];

    private static string path = string.Empty;

    [ClassInitialize]
    public static void CreateDictionary(TestContext context)
    {
        path = Path.Combine(Path.GetTempPath(), $"easyenglish-dictionary-{Guid.NewGuid():N}.db");
        using DictionaryWriter writer = new(path);
        writer.AddEntry("take", "Danh từ", null, null, ["Sự cầm, sự nắm"]);
        writer.AddEntry("take", "Ngoại động từ", "/ˈteɪk/", "/ˈteɪk/", ["Cầm, nắm, giữ", "Lấy"]);
        writer.AddEntry("carry out", "Động từ", null, null, ["Thực hiện"]);
        writer.AddEntry("ice cream", "Danh từ", null, null, ["Kem"]);
        writer.AddEntry("study", "Danh từ", null, null, ["Sự học tập"]);
        writer.AddEntry("check", "Danh từ", null, null, ["Sự kiểm tra"]);
        writer.AddEntry("check", "Ngoại động từ", null, null, ["Kiểm tra"]);
        writer.AddForm("took", "take");
        writer.AddForm("carried", "carry");
        writer.Commit();
    }

    [ClassCleanup]
    public static void DeleteDictionary()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(path);
    }

    [TestMethod]
    public async Task LookupAsync_SameHeadwordInTwoParts_GroupsSensesByPartOfSpeech()
    {
        DictionaryEntry? entry = await new DictionaryService(path).LookupAsync("take");

        Assert.IsNotNull(entry);
        Assert.AreEqual("/ˈteɪk/", entry.IpaUs);
        CollectionAssert.AreEqual(TakeParts, entry.Parts.Select(p => p.PartOfSpeech).ToArray());
        CollectionAssert.AreEqual(TakeVerbSenses, entry.Parts[1].Senses.ToArray());
    }

    [TestMethod]
    [DataRow("took", "take", DisplayName = "Irregular form from the forms table")]
    [DataRow("Studies.", "study", DisplayName = "Regular plural, case and punctuation ignored")]
    [DataRow("carried out", "carry out", DisplayName = "Phrasal verb with an inflected first word")]
    [DataRow("ice creams", "ice cream", DisplayName = "Compound noun with a plural last word")]
    public async Task LookupAsync_InflectedSelection_FindsBaseForm(string selection, string expectedHeadword)
    {
        DictionaryEntry? entry = await new DictionaryService(path).LookupAsync(selection);

        Assert.AreEqual(expectedHeadword, entry?.Headword);
    }

    [TestMethod]
    public async Task LookupAsync_UnknownWord_ReturnsNull()
    {
        Assert.IsNull(await new DictionaryService(path).LookupAsync("xyzzy"));
    }

    [TestMethod]
    public async Task LookupAsync_MissingFile_ReturnsNull()
    {
        DictionaryService missing = new(Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.db"));

        Assert.IsFalse(missing.IsAvailable);
        Assert.IsNull(await missing.LookupAsync("take"));
    }

    [TestMethod]
    public async Task LookupWordsAsync_Sentence_MatchesPhrasesSkipsFunctionWordsAndPrefersVerbSenseForVerbForms()
    {
        IReadOnlyList<DictionaryWord> words = await new DictionaryService(path).LookupWordsAsync("They took the checks and carried out the study.");

        CollectionAssert.AreEqual(
            SentenceWords,
            words.Select(w => $"{w.Text}={w.Headword}:{w.Meaning}").ToArray());
    }
}