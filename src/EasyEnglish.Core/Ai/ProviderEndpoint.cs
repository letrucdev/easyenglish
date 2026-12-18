namespace EasyEnglish.Core.Ai;

public enum EndpointCheck
{
    None,
    Valid,
    Invalid,
    NeedsHttps,
}

// The one place an endpoint typed in Settings becomes a Uri (D85: https unless the host is this machine).
public static class ProviderEndpoint
{
    public static EndpointCheck Parse(string? text, out Uri? endpoint)
    {
        endpoint = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return EndpointCheck.None;
        }

        if (!Uri.TryCreate(text.Trim(), UriKind.Absolute, out Uri? parsed) || (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp))
        {
            return EndpointCheck.Invalid;
        }

        if (parsed.Scheme == Uri.UriSchemeHttp && !parsed.IsLoopback)
        {
            return EndpointCheck.NeedsHttps;
        }

        endpoint = parsed;
        return EndpointCheck.Valid;
    }

    // A key goes out only with an endpoint that passed the check: without one, the SDK sends it to its default host.
    public static bool TryGetUsable(string? text, out Uri? endpoint) => Parse(text, out endpoint) is EndpointCheck.None or EndpointCheck.Valid;
}