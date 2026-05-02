using System.Text.RegularExpressions;

namespace ErrorHandlingDemo.Server.Exceptions;

/// <summary>
/// M4C03/M4C04: Sanitizes exception messages before logging, removing
/// sensitive patterns while preserving diagnostic context.
///
/// The key insight: redact known patterns rather than discarding the whole
/// message — logs remain useful, secrets stay out of the aggregator.
///
/// IMPORTANT: This only catches patterns you know about. You must understand
/// your domain's data to write effective sanitizers. An SSN embedded in a
/// custom message won't match "Password=" — you need explicit patterns for
/// each sensitive field your system can produce.
/// </summary>
public static partial class LogSanitizer
{
    [GeneratedRegex(
        @"(Password|Pwd|PWD|secret|token|api[_\-]?key|apikey|SSN|nationalId|cardNumber|cvv)=([^;,\s""']+)",
        RegexOptions.IgnoreCase)]
    private static partial Regex SensitiveKeyValue();

    // Matches patterns like: ssn=123-45-6789 or ssn=123456789
    [GeneratedRegex(@"\b\d{3}-\d{2}-\d{4}\b|\b\d{9}\b")]
    private static partial Regex SsnPattern();

    // Matches 13-19 digit sequences that look like payment card numbers
    [GeneratedRegex(@"\b(?:\d[ -]?){13,19}\b")]
    private static partial Regex CardPattern();

    public static string Sanitize(string? input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;

        var result = SensitiveKeyValue().Replace(input, "$1=***");
        result = SsnPattern().Replace(result, "***-**-****");
        result = CardPattern().Replace(result, "[card-redacted]");
        return result;
    }
}
