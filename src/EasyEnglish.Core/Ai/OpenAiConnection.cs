using System.ClientModel;

using OpenAI;

namespace EasyEnglish.Core.Ai;

// How every OpenAI-compatible client is set up, for chats and for the model list alike.
internal static class OpenAiConnection
{
    // OpenAI-compatible local servers (LM Studio) need no key, but the SDK requires a non-empty credential.
    private const string NoKeyPlaceholder = "not-needed";

    public static (ApiKeyCredential Credential, OpenAIClientOptions Options) Create(string? apiKey, Uri? endpoint)
    {
        OpenAIClientOptions options = new();
        if (endpoint is not null)
        {
            options.Endpoint = endpoint;
        }

        return (new ApiKeyCredential(string.IsNullOrWhiteSpace(apiKey) ? NoKeyPlaceholder : apiKey), options);
    }
}