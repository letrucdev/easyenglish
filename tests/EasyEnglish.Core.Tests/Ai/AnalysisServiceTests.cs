using EasyEnglish.Core.Ai;
using EasyEnglish.Core.Ai.Analysis;
using EasyEnglish.Core.Data;
using EasyEnglish.Core.Notebook;
using EasyEnglish.Core.Tests.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace EasyEnglish.Core.Tests.Ai;

[TestClass]
public sealed class AnalysisServiceTests : IDisposable
{
    private const string TranslationJson = """{"translation":"Xin chào thế giới."}""";
    private const string OpusModel = "claude-opus-5-5";

    private static readonly ProviderConfig Claude = new("claude-row", AiProvider.Anthropic, OpusModel);
    private static readonly ProviderConfig LocalOllama = new("ollama-row", AiProvider.Ollama, "llama3.1");
    private static readonly ProviderConfig Gemini = new("gemini-row", AiProvider.Gemini, "gemini-model");
    private static readonly LearnerProfile Profile = new(CefrLevel.B1, LearningGoals.Conversation);
    private static readonly AnalysisOptions Normal = new(ExplanationDepth.Standard, PrivateSource: false);
    private static readonly AnalysisOptions Private = new(ExplanationDepth.Standard, PrivateSource: true);

    private SqliteTestDatabase database = null!;
    private FakeTimeProvider clock = null!;
    private FakeChatClientFactory factory = null!;
    private FixedConfiguration configuration = null!;
    private AnalysisService service = null!;

    [TestInitialize]
    public void Initialize()
    {
        database = new SqliteTestDatabase();
        clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 15, 9, 0, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(TimeZoneInfo.Utc);
        factory = new FakeChatClientFactory();
        configuration = new FixedConfiguration(Config([Claude, LocalOllama], limit: null));
        service = new AnalysisService(database, factory, configuration, clock, NullLogger<AnalysisService>.Instance);
    }

    public void Dispose() => database.Dispose();

    [TestMethod]
    public async Task TranslateParagraphAsync_FirstCall_ReturnsResultAndRecordsUsage()
    {
        factory.Clients[AiProvider.Anthropic] = FakeChatClient.Returning(TranslationJson, inputTokens: 1000, outputTokens: 500, cachedTokens: 600);

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(AnalysisStatus.Success, result.Status);
        Assert.IsFalse(result.FromCache);
        Assert.AreEqual(Claude, result.Provider);
        Assert.AreEqual("Xin chào thế giới.", result.Value?.Translation);
        await using EasyEnglishDbContext db = database.CreateDbContext();
        AiUsageRecord usage = await db.AiUsage.SingleAsync();
        Assert.AreEqual(1000, usage.InputTokens);
        Assert.AreEqual(600, usage.CachedInputTokens);
        Assert.AreEqual(500, usage.OutputTokens);
        Assert.AreEqual(11_720, usage.CostMicroUsd);
        Assert.IsTrue(usage.PriceKnown);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_SameTextAgain_ReturnsCachedResultWithoutCallingProvider()
    {
        FakeChatClient claude = FakeChatClient.Returning(TranslationJson);
        factory.Clients[AiProvider.Anthropic] = claude;
        await service.TranslateParagraphAsync("Hello world.", Normal);

        AnalysisResult<ParagraphTranslation> second = await service.TranslateParagraphAsync("  hello   WORLD. ", Normal);

        Assert.AreEqual(AnalysisStatus.Success, second.Status);
        Assert.IsTrue(second.FromCache);
        Assert.AreEqual("Xin chào thế giới.", second.Value?.Translation);
        Assert.AreEqual(1, claude.Calls);
    }

    [TestMethod]
    public async Task CreateMemoryHookAsync_SameRequestTwice_AsksTheProviderEachTimeAndCachesNothing()
    {
        FakeChatClient claude = FakeChatClient.Returning("""{"hook":"re + silient","examples":[]}""");
        factory.Clients[AiProvider.Anthropic] = claude;
        MemoryHookRequest request = new("resilient", ItemKind.Word, "kiên cường", "bật lại", HookStyle.Roots);

        await service.CreateMemoryHookAsync(request, Normal);
        AnalysisResult<MemoryHook> second = await service.CreateMemoryHookAsync(request, Normal);

        Assert.IsFalse(second.FromCache);
        Assert.AreEqual(2, claude.Calls);
        await using EasyEnglishDbContext db = database.CreateDbContext();
        Assert.AreEqual(0, await db.AiResults.CountAsync());
        Assert.AreEqual(2, await db.AiUsage.CountAsync());
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_DifferentDepth_CallsProviderAgain()
    {
        FakeChatClient claude = FakeChatClient.Returning(TranslationJson);
        factory.Clients[AiProvider.Anthropic] = claude;
        await service.TranslateParagraphAsync("Hello world.", Normal);

        await service.TranslateParagraphAsync("Hello world.", new AnalysisOptions(ExplanationDepth.Simpler, PrivateSource: false));

        Assert.AreEqual(2, claude.Calls);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_PrivateSource_UsesOnlyOllama()
    {
        FakeChatClient claude = FakeChatClient.Returning(TranslationJson);
        FakeChatClient ollama = FakeChatClient.Returning(TranslationJson);
        factory.Clients[AiProvider.Anthropic] = claude;
        factory.Clients[AiProvider.Ollama] = ollama;

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Private);

        Assert.AreEqual(LocalOllama, result.Provider);
        Assert.AreEqual(0, claude.Calls);
        Assert.AreEqual(1, ollama.Calls);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_PrivateSourceWithoutOllamaConfigured_NeverCallsRemoteProvider()
    {
        configuration.Value = Config([Claude, Gemini], limit: null);
        FakeChatClient claude = FakeChatClient.Returning(TranslationJson);
        factory.Clients[AiProvider.Anthropic] = claude;

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Private);

        Assert.AreEqual(AnalysisStatus.PrivateNeedsOllama, result.Status);
        Assert.IsNull(result.Value);
        Assert.AreEqual(0, claude.Calls);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_PrivateSourceWithOllamaStopped_ReportsUnreachable()
    {
        factory.Clients[AiProvider.Ollama] = FakeChatClient.Returning(TranslationJson);
        factory.Unreachable.Add(AiProvider.Ollama);

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Private);

        Assert.AreEqual(AnalysisStatus.ProviderUnreachable, result.Status);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_NoProviders_ReportsNoProviderConfigured()
    {
        configuration.Value = Config([], limit: null);

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(AnalysisStatus.NoProviderConfigured, result.Status);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_FirstProviderFails_FallsBackToNext()
    {
        factory.Clients[AiProvider.Anthropic] = FakeChatClient.Throwing();
        FakeChatClient ollama = FakeChatClient.Returning(TranslationJson);
        factory.Clients[AiProvider.Ollama] = ollama;

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(AnalysisStatus.Success, result.Status);
        Assert.AreEqual(LocalOllama, result.Provider);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_EveryProviderFails_ReportsFailed()
    {
        factory.Clients[AiProvider.Anthropic] = FakeChatClient.Throwing();
        factory.Clients[AiProvider.Ollama] = FakeChatClient.Throwing();

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(AnalysisStatus.Failed, result.Status);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_OutputNotMatchingSchema_RetriesOnceThenFallsBack()
    {
        FakeChatClient claude = FakeChatClient.Returning("not json");
        factory.Clients[AiProvider.Anthropic] = claude;
        factory.Clients[AiProvider.Ollama] = FakeChatClient.Returning(TranslationJson);

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(2, claude.Calls);
        Assert.AreEqual(LocalOllama, result.Provider);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_MonthlyLimitReached_SkipsPaidProviderForOllama()
    {
        configuration.Value = Config([Claude, LocalOllama], limit: 10_000);
        await SeedUsageAsync(costMicroUsd: 10_000, at: clock.GetUtcNow().AddDays(-1));
        FakeChatClient claude = FakeChatClient.Returning(TranslationJson);
        factory.Clients[AiProvider.Anthropic] = claude;
        factory.Clients[AiProvider.Ollama] = FakeChatClient.Returning(TranslationJson);

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(LocalOllama, result.Provider);
        Assert.AreEqual(0, claude.Calls);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_MonthlyLimitReachedWithOnlyPaidProvider_ReportsBudgetExceeded()
    {
        configuration.Value = Config([Claude], limit: 10_000);
        await SeedUsageAsync(costMicroUsd: 10_000, at: clock.GetUtcNow());
        factory.Clients[AiProvider.Anthropic] = FakeChatClient.Returning(TranslationJson);

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(AnalysisStatus.BudgetExceeded, result.Status);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_SpendFromPreviousMonth_DoesNotCountTowardLimit()
    {
        configuration.Value = Config([Claude], limit: 10_000);
        await SeedUsageAsync(costMicroUsd: 50_000, at: new DateTimeOffset(2026, 11, 30, 23, 0, 0, TimeSpan.Zero));
        factory.Clients[AiProvider.Anthropic] = FakeChatClient.Returning(TranslationJson);

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(AnalysisStatus.Success, result.Status);
        Assert.AreEqual(0, (await service.GetMonthlySpendAsync()).MicroUsd);
    }

    [TestMethod]
    public async Task AnalyzeSentenceAsync_ValidJson_ParsesEnumRolesAndNestedLists()
    {
        const string Json = """
            {"translation":"Nếu tôi biết.","words":[{"text":"If","lemma":"if","meaning":"nếu","partOfSpeech":"liên từ"}],
             "structure":{"pattern":"If + S + had + V3","segments":[{"text":"If","role":"Conjunction"},{"text":"I","role":"Subject"}]},
             "grammar":[{"name":"Câu điều kiện loại 3","explanation":"giả định","alternativeForm":"Had I known"}],
             "tenses":[{"verbPhrase":"had known","tenseName":"Quá khứ hoàn thành (Past Perfect)","explanation":"had + V3"}]}
            """;
        factory.Clients[AiProvider.Anthropic] = FakeChatClient.Returning(Json);

        AnalysisResult<SentenceAnalysis> result = await service.AnalyzeSentenceAsync("If I had known.", Normal);

        SentenceAnalysis analysis = result.Value!;
        Assert.AreEqual("Nếu tôi biết.", analysis.Translation);
        Assert.AreEqual(SegmentRole.Subject, analysis.Structure.Segments[1].Role);
        Assert.AreEqual("Had I known", Assert.ContainsSingle(analysis.Grammar).AlternativeForm);
        Assert.AreEqual("had known", Assert.ContainsSingle(analysis.Tenses).VerbPhrase);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_PrivateSourceWithRemoteOllama_NeverCallsIt()
    {
        configuration.Value = Config([LocalOllama with { Endpoint = new Uri("http://192.168.1.20:11434") }], limit: null);
        FakeChatClient ollama = FakeChatClient.Returning(TranslationJson);
        factory.Clients[AiProvider.Ollama] = ollama;

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Private);

        Assert.AreEqual(AnalysisStatus.PrivateNeedsOllama, result.Status);
        Assert.AreEqual(0, ollama.Calls);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_MonthlyLimitReachedWithUnpricedModel_ReportsBudgetExceeded()
    {
        configuration.Value = Config([Gemini], limit: 10_000);
        await SeedUsageAsync(costMicroUsd: 10_000, at: clock.GetUtcNow());
        FakeChatClient gemini = FakeChatClient.Returning(TranslationJson);
        factory.Clients[AiProvider.Gemini] = gemini;

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(AnalysisStatus.BudgetExceeded, result.Status);
        Assert.AreEqual(0, gemini.Calls);
    }

    [TestMethod]
    public async Task GetMonthlySpendAsync_CallToUnpricedModel_SaysPricesAreMissing()
    {
        configuration.Value = Config([Gemini], limit: null);
        factory.Clients[AiProvider.Gemini] = FakeChatClient.Returning(TranslationJson, inputTokens: 100, outputTokens: 100);

        await service.TranslateParagraphAsync("Hello world.", Normal);

        MonthlySpend spend = await service.GetMonthlySpendAsync();
        Assert.AreEqual(0, spend.MicroUsd);
        Assert.IsTrue(spend.IncludesUnknownPrices);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_SameResultCachedMeanwhile_KeepsAnswerAndCallsNoOtherProvider()
    {
        string key = AnalysisService.CacheKey(AnalysisTask.TranslateParagraph, Claude, Profile, ExplanationDepth.Standard, "Hello world.", null);
        FakeChatClient ollama = FakeChatClient.Returning(TranslationJson);
        factory.Clients[AiProvider.Ollama] = ollama;
        factory.Clients[AiProvider.Anthropic] = new FakeChatClient((_, _) =>
        {
            // A parallel request for the same text stores its result while this one waits for the provider.
            using EasyEnglishDbContext db = database.CreateDbContext();
            db.AiResults.Add(new AiResult { CacheKey = key, Model = OpusModel, ResultJson = TranslationJson, CreatedAt = clock.GetUtcNow() });
            db.SaveChanges();
            return new Microsoft.Extensions.AI.ChatResponse(new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.Assistant, TranslationJson));
        });

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(AnalysisStatus.Success, result.Status);
        Assert.AreEqual(Claude, result.Provider);
        Assert.AreEqual(0, ollama.Calls);
        await using EasyEnglishDbContext check = database.CreateDbContext();
        Assert.AreEqual(1, await check.AiUsage.CountAsync());
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_UnreadableCachedResult_AsksProviderAgain()
    {
        string key = AnalysisService.CacheKey(AnalysisTask.TranslateParagraph, Claude, Profile, ExplanationDepth.Standard, "Hello world.", null);
        await using (EasyEnglishDbContext db = database.CreateDbContext())
        {
            db.AiResults.Add(new AiResult { CacheKey = key, Model = OpusModel, ResultJson = "{broken", CreatedAt = clock.GetUtcNow() });
            await db.SaveChangesAsync();
        }

        FakeChatClient claude = FakeChatClient.Returning(TranslationJson);
        factory.Clients[AiProvider.Anthropic] = claude;

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(AnalysisStatus.Success, result.Status);
        Assert.AreEqual(1, claude.Calls);
        Assert.IsFalse(result.FromCache);
    }

    [TestMethod]
    public void CacheKey_ChangesWithModelLevelAndText_ButNotWithSpacing()
    {
        string baseKey = AnalysisService.CacheKey(AnalysisTask.AnalyzeSentence, Claude, Profile, ExplanationDepth.Standard, "If I had known.", null);

        Assert.AreEqual(baseKey, AnalysisService.CacheKey(AnalysisTask.AnalyzeSentence, Claude, Profile, ExplanationDepth.Standard, " if  i had KNOWN. ", null));
        Assert.AreNotEqual(baseKey, AnalysisService.CacheKey(AnalysisTask.AnalyzeSentence, Claude with { Model = "claude-haiku-5-5" }, Profile, ExplanationDepth.Standard, "If I had known.", null));
        Assert.AreNotEqual(baseKey, AnalysisService.CacheKey(AnalysisTask.AnalyzeSentence, Claude, Profile with { Level = CefrLevel.C1 }, ExplanationDepth.Standard, "If I had known.", null));
        Assert.AreNotEqual(baseKey, AnalysisService.CacheKey(AnalysisTask.AnalyzeSentence, Claude, Profile, ExplanationDepth.Standard, "If I had seen.", null));
        Assert.AreEqual(AiResult.CacheKeyLength, baseKey.Length);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_ServedByFallback_PricesEachAttemptAtTheModelThatRanIt()
    {
        // D94: Opus declined after reading 100 tokens; Sonnet answered with 1000 in and 500 out.
        const string Reply = """
            {"id":"msg_1","type":"message","role":"assistant","model":"claude-sonnet-5-5","content":[],"stop_reason":"end_turn","stop_sequence":null,
             "usage":{"input_tokens":1000,"output_tokens":500,"cache_read_input_tokens":0,"cache_creation_input_tokens":0,
               "iterations":[{"type":"message","model":"claude-opus-5-5","input_tokens":100,"output_tokens":0,"cache_read_input_tokens":0,"cache_creation_input_tokens":0},
                             {"type":"fallback_message","model":"claude-sonnet-5-5","input_tokens":1000,"output_tokens":500,"cache_read_input_tokens":0,"cache_creation_input_tokens":0}]}}
            """;
        Anthropic.Models.Beta.Messages.BetaMessage raw = System.Text.Json.JsonSerializer.Deserialize<Anthropic.Models.Beta.Messages.BetaMessage>(Reply)!;
        factory.Clients[AiProvider.Anthropic] = new FakeChatClient((_, _) =>
            new Microsoft.Extensions.AI.ChatResponse(new Microsoft.Extensions.AI.ChatMessage(Microsoft.Extensions.AI.ChatRole.Assistant, TranslationJson)) { RawRepresentation = raw });

        await service.TranslateParagraphAsync("Hello world.", Normal);

        await using EasyEnglishDbContext db = database.CreateDbContext();
        Dictionary<string, long> costs = await db.AiUsage.ToDictionaryAsync(u => u.Model, u => u.CostMicroUsd);
        Assert.AreEqual(400, costs[ClaudeModelIds.Opus]);
        Assert.AreEqual(7_000, costs[ClaudeModelIds.Sonnet]);
    }

    [TestMethod]
    public async Task TranslateParagraphAsync_AnswerBringsSpendNearTheLimit_SaysSo()
    {
        configuration.Value = Config([Claude], limit: 10_000);
        await SeedUsageAsync(7_000, clock.GetUtcNow());
        factory.Clients[AiProvider.Anthropic] = FakeChatClient.Returning(TranslationJson, inputTokens: 250);

        AnalysisResult<ParagraphTranslation> result = await service.TranslateParagraphAsync("Hello world.", Normal);

        Assert.AreEqual(AnalysisStatus.Success, result.Status);
        Assert.IsTrue(result.NearMonthlyLimit);
    }

    private static AiConfiguration Config(IReadOnlyList<ProviderConfig> providers, long? limit) =>
        new(providers, limit, Profile, Pricing.Defaults);

    private async Task SeedUsageAsync(long costMicroUsd, DateTimeOffset at)
    {
        await using EasyEnglishDbContext db = database.CreateDbContext();
        db.AiUsage.Add(new AiUsageRecord { Provider = AiProvider.Anthropic, Model = OpusModel, CostMicroUsd = costMicroUsd, PriceKnown = true, CreatedAt = at });
        await db.SaveChangesAsync();
    }
}