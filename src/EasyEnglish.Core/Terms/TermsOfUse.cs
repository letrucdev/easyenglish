namespace EasyEnglish.Core.Terms;

// Which terms of use the user has agreed to (D113). A version is the effective date at the top of TERMS.md.
public static class TermsOfUse
{
    // Raise it with every change to TERMS.md, so every user is asked to agree again.
    public static DateOnly CurrentVersion { get; } = new(2026, 12, 18);

    public static bool IsAccepted(DateOnly? acceptedVersion) => acceptedVersion >= CurrentVersion;
}