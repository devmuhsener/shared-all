using Shared.Core.Domain.Exceptions;

namespace Shared.Core.Domain.VOs;

public record Slug
{
    internal Slug(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new BadRequestException("Slug is required.", "SLUG_REQUIRED");
        if (value.Length is < 1 or > 255)
            throw new BadRequestException("Slug length must be between 1 and 255.", "SLUG_INVALID_LENGTH");
        Value = value;
    }

    public string Value { get; init; }

    public static Slug Create(string text)
    {
        return SlugUtil.ToSlug(text);
    }

    public static implicit operator string(Slug slug)
    {
        return slug?.Value ?? string.Empty;
    }

    public static implicit operator Slug(string value)
    {
        return new Slug(value);
    }
}