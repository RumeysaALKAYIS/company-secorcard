namespace Application.Features.Customers.Commands;

/// <summary>Field limits and normalization shared by create and update.</summary>
internal static class CustomerFieldRules
{
    public const int TitleMaxLength = 200;
    public const int ContactMaxLength = 500;
    public const int TagMaxLength = 50;
    public const int MaxTags = 20;

    public static List<string> NormalizeTags(IEnumerable<string>? tags) =>
        tags is null ? [] : tags.Select(t => t.Trim()).Where(t => t.Length > 0).Distinct(StringComparer.Ordinal).ToList();
}
