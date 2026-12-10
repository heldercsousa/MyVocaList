namespace MyVocaList.Services;

/// <summary>The User-Agent sent to the open music and knowledge services (REQ-MSRC-10).</summary>
public static class UserAgentBuilder
{
    /// <summary>Builds <c>MyVocaList/&lt;version&gt; (&lt;contact&gt;)</c>; the bare product token when contact is blank.</summary>
    public static string Build(string version, string? contact) =>
        string.IsNullOrWhiteSpace(contact)
            ? $"MyVocaList/{version}"
            : $"MyVocaList/{version} ({contact.Trim()})";
}
