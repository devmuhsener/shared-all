using System.Text.RegularExpressions;
using Shared.Core.Domain.Exceptions;

namespace Shared.Core.Domain.VOs;

public partial record LanguagePreference
{
    public const string ErrorCodeInvalidFormat = "LANGUAGE_PREFERENCE_INVALID_FORMAT";
    public const string PropertyName = "language_preference";

    [GeneratedRegex("^[a-z]{2}$", RegexOptions.Compiled)]
    private static partial Regex IsoCodeRegex();

    public string Value { get; init; }

    public LanguagePreference(string value)
    {
        var result = Validate(value);
        if (!result.IsValid)
        {
            throw new ValidationException(result.Errors);
        }

        Value = Normalize(value)!;
    }

    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return value.Trim().ToLowerInvariant();
    }

    public static DomainValidationResult Validate(string? value)
    {
        var result = new DomainValidationResult();
        var normalized = Normalize(value);

        if (normalized is not null && !IsoCodeRegex().IsMatch(normalized))
        {
            result.Errors.Add(new DomainValidationError(
                ErrorCodeInvalidFormat,
                "Language preference must be an ISO 639-1 two-letter code.",
                PropertyName));
        }

        return result;
    }

    public static LanguagePreference? TryCreate(string? value)
    {
        var normalized = Normalize(value);
        if (normalized is null) return null;
        return new LanguagePreference(normalized);
    }

    public static implicit operator string?(LanguagePreference? preference) => preference?.Value;
}
