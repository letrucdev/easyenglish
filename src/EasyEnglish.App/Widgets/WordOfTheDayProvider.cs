using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;

using EasyEnglish.App.Infrastructure;
using EasyEnglish.App.Settings;
using EasyEnglish.Core.Review;
using EasyEnglish.Core.Terms;

using Microsoft.Extensions.Logging;
using Microsoft.Windows.Widgets.Providers;

namespace EasyEnglish.App.Widgets;

// The "Từ của ngày" widget on the Windows 11 Widgets board (D27, D121-D124), following
// https://learn.microsoft.com/windows/apps/develop/widgets/implement-widget-provider-cs
// The board calls in on COM threads; each widget's state travels in its CustomState, so it survives a restart.
[ComVisible(true)]
[ComDefaultInterface(typeof(IWidgetProvider))]
[Guid(ClassId)]
public sealed partial class WordOfTheDayProvider(
    WordOfTheDayService picker,
    ReviewService review,
    SettingsStore settings,
    ILogger<WordOfTheDayProvider> logger) : IWidgetProvider, IDisposable
{
    // Also in Package.appxmanifest (com:Class and CreateInstance).
    public const string ClassId = "6A3B2E4D-8C71-4F0A-9B5E-2D7C4E1F8A90";

    private const string DefinitionId = "WordOfTheDay";
    private const string RevealVerb = "reveal";
    private const string OpenVerb = "open";
    private const string TemplateFile = "Widgets\\WordOfTheDay.json";

    private static readonly Lazy<string> Template = new(() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, TemplateFile)));

    private readonly ConcurrentDictionary<string, WidgetState> widgets = new();
    private readonly SemaphoreSlim updating = new(1, 1);

    // "Ôn ngay", or a button that opens the app when there is nothing to show.
    public event EventHandler? OpenRequested;

    // How many widgets the board shows right now; the widget-only process ends when none is shown (D124).
    public event EventHandler<int>? ActiveCountChanged;

    public void RecoverWidgets()
    {
        try
        {
            foreach (WidgetInfo info in WidgetManager.GetDefault().GetWidgetInfos() ?? [])
            {
                widgets.TryAdd(info.WidgetContext.Id, WidgetState.Read(info.CustomState));
            }
        }
        catch (COMException exception)
        {
            LogWidgetsUnavailable(exception);
        }
    }

    public void CreateWidget(WidgetContext widgetContext)
    {
        widgets[widgetContext.Id] = new WidgetState();
        UpdateAsync(widgetContext.Id).Forget();
    }

    public void DeleteWidget(string widgetId, string customState)
    {
        widgets.TryRemove(widgetId, out _);
        ReportActiveCount();
    }

    public void Activate(WidgetContext widgetContext)
    {
        widgets.GetOrAdd(widgetContext.Id, _ => new WidgetState()).IsActive = true;
        ReportActiveCount();
        UpdateAsync(widgetContext.Id).Forget();
    }

    public void Deactivate(string widgetId)
    {
        if (widgets.TryGetValue(widgetId, out WidgetState? state))
        {
            state.IsActive = false;
        }

        ReportActiveCount();
    }

    public void OnActionInvoked(WidgetActionInvokedArgs actionInvokedArgs)
    {
        string widgetId = actionInvokedArgs.WidgetContext.Id;
        if (actionInvokedArgs.Verb == RevealVerb)
        {
            UpdateAsync(widgetId, reveal: true).Forget();
        }
        else if (actionInvokedArgs.Verb == OpenVerb)
        {
            OpenRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    // The card lays itself out from $host.widgetSize; the new size only needs fresh data.
    public void OnWidgetContextChanged(WidgetContextChangedArgs contextChangedArgs) => UpdateAsync(contextChangedArgs.WidgetContext.Id).Forget();

    // After a review, an edit or a delete: the item shown may no longer be due.
    public async Task RefreshAllAsync()
    {
        foreach (string widgetId in widgets.Keys)
        {
            await UpdateAsync(widgetId);
        }
    }

    public void Dispose() => updating.Dispose();

    public int ActiveCount => widgets.Values.Count(w => w.IsActive);

    private void ReportActiveCount() => ActiveCountChanged?.Invoke(this, ActiveCount);

    // One update at a time, so a reveal and a change of item never interleave.
    private async Task UpdateAsync(string widgetId, bool reveal = false)
    {
        await updating.WaitAsync();
        try
        {
            if (!widgets.TryGetValue(widgetId, out WidgetState? state))
            {
                return;
            }

            state.Revealed |= reveal;
            JsonObject data = await BuildDataAsync(state);
            WidgetUpdateRequestOptions options = new(widgetId)
            {
                Template = Template.Value,
                Data = data.ToJsonString(),
                CustomState = state.Write(),
            };
            WidgetManager.GetDefault().UpdateWidget(options);
        }
        catch (Exception exception) when (exception is COMException or IOException or System.Data.Common.DbException)
        {
            // A widget the board dropped meanwhile, or a database that is busy: the next activation tries again.
            LogUpdateFailed(exception);
        }
        finally
        {
            updating.Release();
        }
    }

    private async Task<JsonObject> BuildDataAsync(WidgetState state)
    {
        AppSettings current = settings.Current;

        // D113: before the terms are agreed to, nothing reads the notebook.
        if (!TermsOfUse.IsAccepted(current.AcceptedTermsVersion))
        {
            return Message(Texts.WidgetStartApp);
        }

        WordOfTheDay pick = await picker.PickAsync(state.Shown, current.PrivateApps);
        if (pick.Item is not { } item)
        {
            state.Shown = null;
            return Message(pick.Status == WordOfTheDayStatus.EmptyNotebook ? Texts.WidgetEmptyNotebook : Texts.WidgetNothingToShow);
        }

        if (state.Shown?.ItemId != item.ItemId)
        {
            state.Revealed = false;
        }

        state.Shown = new ShownItem(item.ItemId, pick.ShownAt, pick.Status);
        int due = (await review.GetCountsAsync()).Total;
        return new JsonObject
        {
            ["hasItem"] = true,
            ["term"] = item.Term,
            ["meaning"] = item.Meaning,
            ["revealed"] = state.Revealed,
            ["caption"] = Texts.WidgetCaption(Texts.Kind(item.Kind), pick.Status == WordOfTheDayStatus.Due),
            ["revealText"] = Texts.WidgetReveal,
            ["openText"] = due > 0 ? Texts.WidgetReviewNow(due) : Texts.WidgetOpenApp,
        };
    }

    private static JsonObject Message(string message) => new()
    {
        ["hasItem"] = false,
        ["message"] = message,
        ["openText"] = Texts.WidgetOpenApp,
    };

    [LoggerMessage(Level = LogLevel.Warning, Message = "The Widgets board could not be reached.")]
    private partial void LogWidgetsUnavailable(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A widget could not be updated.")]
    private partial void LogUpdateFailed(Exception exception);

    private sealed class WidgetState
    {
        public bool IsActive { get; set; }

        public ShownItem? Shown { get; set; }

        public bool Revealed { get; set; }

        public static WidgetState Read(string? customState)
        {
            if (string.IsNullOrWhiteSpace(customState))
            {
                return new WidgetState();
            }

            try
            {
                StoredState? stored = JsonSerializer.Deserialize(customState, WidgetJsonContext.Default.StoredState);
                return stored is null
                    ? new WidgetState()
                    : new WidgetState
                    {
                        Shown = stored.ItemId is long id ? new ShownItem(id, DateTimeOffset.FromUnixTimeMilliseconds(stored.ShownAt), stored.Status) : null,
                        Revealed = stored.Revealed,
                    };
            }
            catch (JsonException)
            {
                return new WidgetState();
            }
        }

        public string Write() => JsonSerializer.Serialize(
            new StoredState(Shown?.ItemId, Shown?.ShownAt.ToUnixTimeMilliseconds() ?? 0, Shown?.Status ?? WordOfTheDayStatus.Due, Revealed),
            WidgetJsonContext.Default.StoredState);
    }
}

// What a widget keeps between runs: the item shown, since when (Unix milliseconds, D31), why, and whether it was turned over.
internal sealed record StoredState(long? ItemId, long ShownAt, WordOfTheDayStatus Status, bool Revealed);

[System.Text.Json.Serialization.JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[System.Text.Json.Serialization.JsonSerializable(typeof(StoredState))]
internal sealed partial class WidgetJsonContext : System.Text.Json.Serialization.JsonSerializerContext;