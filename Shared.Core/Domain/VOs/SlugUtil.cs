using System.Text.RegularExpressions;
using Slugify;

namespace Shared.Core.Domain.VOs;

public static class SlugUtil
{
    private static readonly SlugHelper SlugHelper;
    private static readonly Regex MultipleHyphensRegex = new(@"-+", RegexOptions.Compiled);

    static SlugUtil()
    {
        var config = new SlugHelperConfiguration();
        config.StringReplacements.Add(".", "-");
        config.StringReplacements.Add("ş", "s");
        config.StringReplacements.Add("ö", "o");
        config.StringReplacements.Add("ğ", "g");
        config.StringReplacements.Add("ı", "i");
        config.StringReplacements.Add("İ", "ı");
        config.StringReplacements.Add("ç", "c");
        config.StringReplacements.Add("ü", "u");
        SlugHelper = new SlugHelper(config);
    }

    public static Slug ToSlug(string value)
    {
        var trimmed = value.Trim();
        var slug = SlugHelper.GenerateSlug(trimmed);
        slug = MultipleHyphensRegex.Replace(slug, "-").Trim('-');
        return new Slug(slug);
    }
}