using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Notebook;

namespace EasyEnglish.Core.Tests.Ai;

[TestClass]
public sealed class PromptsTests
{
    [TestMethod]
    public void BuildRequest_Sentence_CarriesLevelGoalsDepthAndTaggedText()
    {
        LearnerProfile profile = new(CefrLevel.B1, LearningGoals.Conversation | LearningGoals.Exams);

        string request = Prompts.BuildRequest(AnalysisTask.AnalyzeSentence, "If I had known.", null, profile, ExplanationDepth.Simpler);

        Assert.Contains("Learner CEFR level: B1", request);
        Assert.Contains("Learner goals: everyday conversation, IELTS/TOEIC exams", request);
        Assert.Contains("Explanation depth: simpler than usual for the level", request);
        Assert.Contains("<selected_text>If I had known.</selected_text>", request);
        Assert.DoesNotContain("<context>", request);
    }

    [TestMethod]
    public void MemoryHookContext_RootsForAGrammarPoint_AsksForAPatternFormula()
    {
        string context = Prompts.MemoryHookContext(ItemKind.Tense, "Hiện tại hoàn thành tiếp diễn", null, HookStyle.Roots);

        Assert.Contains("Item kind: Tense", context);
        Assert.Contains("Hook style: pattern", context);
        Assert.DoesNotContain("Previous hook", context);
    }

    [TestMethod]
    public void MemoryHookContext_RootsForAWordWithAPreviousHook_AsksForWordRootsAndNamesTheOldHook()
    {
        string context = Prompts.MemoryHookContext(ItemKind.Word, "kiên cường", "bật lại như lò xo", HookStyle.Roots);

        Assert.Contains("Hook style: word roots", context);
        Assert.Contains("Previous hook: bật lại như lò xo", context);
    }

    [TestMethod]
    public void BuildRequest_WordWithContext_IncludesContextTag()
    {
        LearnerProfile profile = new(CefrLevel.A2, LearningGoals.None);

        string request = Prompts.BuildRequest(AnalysisTask.ExplainWord, "took off", "Sales took off.", profile, ExplanationDepth.Standard);

        Assert.Contains("<context>Sales took off.</context>", request);
        Assert.Contains("Learner goals: general English", request);
    }
}