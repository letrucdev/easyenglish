using System.Runtime.InteropServices;
using System.Xml.Linq;

using EasyEnglish.Core.Review;

using Microsoft.Extensions.Logging;

using Windows.Globalization;
using Windows.Media.Capture;
using Windows.Media.SpeechRecognition;
using Windows.Storage;

namespace EasyEnglish.App.Speech;

public enum ListenStatus
{
    Heard,

    // Speech that did not match the expected words, or silence.
    NotRecognized,
    MicrophoneDenied,
    NoMicrophone,

    // English (United States) speech recognition is not installed.
    NotInstalled,
    Failed,
}

// Heard: the recognised texts, best first; Confident: Windows rated the best one High or Medium.
public sealed record ListenResult(ListenStatus Status, IReadOnlyList<string> Heard, bool Confident);

// "Say it aloud" (D20, D115): Windows speech recognition, offline, with a grammar of the expected words plus a GARBAGE
// rule, so other speech comes back rejected instead of being forced onto the expected words. Requires package
// identity and the microphone capability: https://learn.microsoft.com/windows/apps/develop/input/speech-recognition ,
// grammars run on the device: https://learn.microsoft.com/windows/apps/design/input/speech-interactions
public static partial class PronunciationListener
{
    public const string RecognitionLanguage = "en-US";

    private const string GrammarFileName = "spoken-answer.grxml";
    private const string SrgsNamespace = "http://www.w3.org/2001/06/grammar";
    private const string RootRule = "answer";
    private const int MaxAlternates = 3;

    // HRESULTs from https://learn.microsoft.com/windows/apps/develop/input/speech-recognition and
    // https://learn.microsoft.com/windows/apps/design/input/specify-the-speech-recognizer-language
    private const int NoCaptureDevice = -1072845856; // 0xC00DABE0, MF_E_NO_CAPTURE_DEVICES_AVAILABLE
    private const int LanguageNotFound = unchecked((int)0x8004503A);

    private static readonly TimeSpan InitialSilence = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan EndSilence = TimeSpan.FromSeconds(1.2);

    // True when English (United States) speech recognition is installed; a new language needs a restart of Windows.
    public static bool IsInstalled
    {
        get
        {
            try
            {
                return SpeechRecognizer.SupportedGrammarLanguages.Any(l => string.Equals(l.LanguageTag, RecognitionLanguage, StringComparison.OrdinalIgnoreCase));
            }
            catch (COMException)
            {
                // A Windows edition without speech recognition: the question type is simply not offered.
                return false;
            }
        }
    }

    public static async Task<ListenResult> ListenAsync(string expected, ILogger logger, CancellationToken cancellationToken)
    {
        if (!IsInstalled)
        {
            return Result(ListenStatus.NotInstalled);
        }

        if (await CheckMicrophoneAsync(logger) is ListenStatus microphone)
        {
            return Result(microphone);
        }

        try
        {
            using SpeechRecognizer recognizer = new(new Language(RecognitionLanguage));
            recognizer.Timeouts.InitialSilenceTimeout = InitialSilence;
            recognizer.Timeouts.EndSilenceTimeout = EndSilence;
            recognizer.Constraints.Add(new SpeechRecognitionGrammarFileConstraint(await WriteGrammarAsync(expected)));
            SpeechRecognitionCompilationResult compiled = await recognizer.CompileConstraintsAsync();
            if (compiled.Status != SpeechRecognitionResultStatus.Success)
            {
                return Result(ListenStatus.Failed);
            }

            SpeechRecognitionResult result = await recognizer.RecognizeAsync().AsTask(cancellationToken);
            // The GARBAGE rule matches with "..." as its text, which has no words.
            if (result.Status != SpeechRecognitionResultStatus.Success || result.Confidence == SpeechRecognitionConfidence.Rejected
                || AnswerChecker.WordsOnly(result.Text).Length == 0)
            {
                return Result(ListenStatus.NotRecognized);
            }

            List<string> heard = [result.Text, .. result.GetAlternates(MaxAlternates).Select(a => a.Text)];
            bool confident = result.Confidence is SpeechRecognitionConfidence.High or SpeechRecognitionConfidence.Medium;
            return new ListenResult(ListenStatus.Heard, heard.Distinct(StringComparer.OrdinalIgnoreCase).ToList(), confident);
        }
        catch (COMException exception) when (exception.HResult == LanguageNotFound)
        {
            return Result(ListenStatus.NotInstalled);
        }
        catch (UnauthorizedAccessException)
        {
            return Result(ListenStatus.MicrophoneDenied);
        }
        catch (Exception exception) when (exception is COMException or InvalidOperationException)
        {
            // A busy device, a driver error or a recogniser failure must not end the review session.
            LogListenFailed(logger, exception);
            return Result(ListenStatus.Failed);
        }
    }

    private static ListenResult Result(ListenStatus status) => new(status, [], Confident: false);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Speech recognition failed")]
    private static partial void LogListenFailed(ILogger logger, Exception exception);

    // Windows reports a denied or missing microphone when audio capture starts.
    private static async Task<ListenStatus?> CheckMicrophoneAsync(ILogger logger)
    {
        try
        {
            using MediaCapture capture = new();
            await capture.InitializeAsync(new MediaCaptureInitializationSettings { StreamingCaptureMode = StreamingCaptureMode.Audio });
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return ListenStatus.MicrophoneDenied;
        }
        catch (COMException exception) when (exception.HResult == NoCaptureDevice)
        {
            return ListenStatus.NoMicrophone;
        }
        catch (COMException exception)
        {
            LogListenFailed(logger, exception);
            return ListenStatus.Failed;
        }
    }

    // <grammar root="answer"><rule id="answer"><one-of><item>expected words</item><item><ruleref special="GARBAGE"/></item>
    private static async Task<StorageFile> WriteGrammarAsync(string expected)
    {
        XNamespace srgs = SrgsNamespace;
        XDocument grammar = new(
            new XElement(
                srgs + "grammar",
                new XAttribute("version", "1.0"),
                new XAttribute(XNamespace.Xml + "lang", RecognitionLanguage),
                new XAttribute("root", RootRule),
                new XElement(
                    srgs + "rule",
                    new XAttribute("id", RootRule),
                    new XAttribute("scope", "public"),
                    new XElement(
                        srgs + "one-of",
                        new XElement(srgs + "item", AnswerChecker.WordsOnly(expected)),
                        new XElement(srgs + "item", new XElement(srgs + "ruleref", new XAttribute("special", "GARBAGE")))))));

        StorageFile file = await ApplicationData.Current.TemporaryFolder.CreateFileAsync(GrammarFileName, CreationCollisionOption.ReplaceExisting);
        await FileIO.WriteTextAsync(file, grammar.ToString());
        return file;
    }
}