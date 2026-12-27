namespace Klyroo.Dashboard;

/// <summary>
/// The links the blocks draw from their items (<c>DashboardListItem.Href</c>, <c>DashboardDetailsItem.Href</c>, <c>DashboardAlertItem.ActionHref</c>).
/// Items often come from data, so an address that would run script when clicked (<c>javascript:</c>, <c>vbscript:</c>) or open a document of its own
/// (<c>data:</c>) is not drawn as a link: the item shows as if it had no address. Relative addresses and every other scheme (<c>https:</c>, <c>mailto:</c>,
/// <c>tel:</c>, an app scheme) are kept as they are.
/// </summary>
internal static class DashboardLinks
{
    /// <summary>The address to put in <c>href</c>, or <see langword="null"/> when there is none or it is refused.</summary>
    public static string? Safe(string? href)
    {
        if (string.IsNullOrWhiteSpace(href)) return null;
        // A browser drops tabs and line breaks anywhere in an address, and leading spaces and control characters, before it reads the scheme:
        // "java\tscript:" and " javascript:" are javascript: too.
        Span<char> scheme = stackalloc char[16];
        var length = 0;
        foreach (var ch in href)
        {
            if (ch <= ' ' || ch == '\u007F') continue;
            if (ch == ':') return IsRefused(scheme[..length]) ? null : href;
            // No scheme before the first '/', '?' or '#': a relative address. A scheme is short: past 16 characters it is none of the refused ones.
            if (ch is '/' or '?' or '#' or '\\' || length == scheme.Length) return href;
            scheme[length++] = char.ToLowerInvariant(ch);
        }
        return href;
    }

    private static bool IsRefused(ReadOnlySpan<char> scheme) => scheme is "javascript" or "vbscript" or "data";
}
