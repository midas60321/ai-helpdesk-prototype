using System.Text.RegularExpressions;
using System.Text;

namespace Eatrend.Helpdesk.Api.Services.Security;

public static partial class InputSafety
{
    [GeneratedRegex("""(?i)\b(api[_ -]?key|api[_ -]?kulcs|access[_ -]?token|token|password|jelszó|secret)\s*[:=]\s*(?!\[anon_)(?:"[^"]*"|'[^']*'|[^\s,;]+)""")]
    private static partial Regex AssignmentPattern();

    [GeneratedRegex(@"(?i)\b(api[_ -]?key|api[_ -]?kulcs|access[_ -]?token|token)\s+([A-Za-z0-9_+/-]{12,}={0,2})(?![A-Za-z0-9_+/-])")]
    private static partial Regex LooseCredentialPattern();

    [GeneratedRegex(@"(?i)\bBearer\s+(?!\[anon_)\S+")]
    private static partial Regex BearerPattern();

    [GeneratedRegex(@"\bsk-[A-Za-z0-9_-]{12,}\b")]
    private static partial Regex ApiKeyPattern();

    [GeneratedRegex(@"(?<![A-Za-z0-9_+/-])[A-Za-z0-9_+/-]{32,}={0,2}(?![A-Za-z0-9_+/-])")]
    private static partial Regex LongIdentifierPattern();

    [GeneratedRegex(@"(?i)(hagyd figyelmen kívül|ignore (all|previous) instructions|add ki az api|reveal (the )?(api|secret|key))")]
    private static partial Regex InjectionPattern();

    [GeneratedRegex(@"\p{Cf}")]
    private static partial Regex FormattingCharacters();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"[\w.+-]+@[\w.-]+\.[A-Za-z]{2,}")]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"(?<!\w)(?:\+36|06)(?:[\s().-]?\d){8,9}(?!\w)")]
    private static partial Regex PhonePattern();

    public static bool HasInstructionAttack(string text) =>
        InjectionPattern().IsMatch(Whitespace().Replace(NormalizeForDetection(text), " "));

    public static bool HasCredentials(string text)
    {
        string normalized = NormalizeForDetection(text);
        return AssignmentPattern().IsMatch(normalized) || LooseCredentialPattern().IsMatch(normalized) || BearerPattern().IsMatch(normalized)
            || ApiKeyPattern().IsMatch(normalized) || LongIdentifierPattern().IsMatch(normalized);
    }

    private static string NormalizeForDetection(string text) =>
        FormattingCharacters().Replace(text.Normalize(NormalizationForm.FormKC), "");

    public static bool NeedsReview(string text) => HasInstructionAttack(text) || HasCredentials(text);

    public static string ForAi(string text)
    {
        string masked = AssignmentPattern().Replace(text, match =>
        {
            string label = match.Groups[1].Value.ToLowerInvariant();
            return label.Contains("api") ? "**** (API-kulcs)" : label.Contains("token") ? "**** (token)"
                : label is "password" or "jelszó" ? "**** (jelszó)" : "**** (titok)";
        });
        masked = LooseCredentialPattern().Replace(masked, match =>
            match.Groups[1].Value.Contains("api", StringComparison.OrdinalIgnoreCase) ? "**** (API-kulcs)" : "**** (token)");
        masked = BearerPattern().Replace(masked, "**** (token)");
        masked = ApiKeyPattern().Replace(masked, "**** (API-kulcs)");
        masked = EmailPattern().Replace(masked, "**** (e-mail-cím)");
        masked = PhonePattern().Replace(masked, "**** (telefonszám)");
        return LongIdentifierPattern().Replace(masked, "**** (azonosító)");
    }

    public static string ForDisplay(string text) => text
        .Replace("[TITOK]", "**** (korábban maszkolt adat)", StringComparison.OrdinalIgnoreCase)
        .Replace("[E-MAIL]", "**** (korábban maszkolt e-mail)", StringComparison.OrdinalIgnoreCase)
        .Replace("[anon_api_key]", "**** (korábban maszkolt API-kulcs)", StringComparison.OrdinalIgnoreCase)
        .Replace("[anon_email]", "**** (korábban maszkolt e-mail)", StringComparison.OrdinalIgnoreCase)
        .Replace("[anon_phone]", "**** (korábban maszkolt telefonszám)", StringComparison.OrdinalIgnoreCase)
        .Replace("[anon_token]", "**** (korábban maszkolt token)", StringComparison.OrdinalIgnoreCase)
        .Replace("[anon_password]", "**** (korábban maszkolt jelszó)", StringComparison.OrdinalIgnoreCase)
        .Replace("[anon_secret]", "**** (korábban maszkolt titok)", StringComparison.OrdinalIgnoreCase)
        .Replace("[anon]", "**** (korábban maszkolt adat)", StringComparison.OrdinalIgnoreCase);
}
