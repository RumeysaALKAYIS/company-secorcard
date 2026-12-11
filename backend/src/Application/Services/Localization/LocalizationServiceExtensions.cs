using NArchitecture.Core.Localization.Abstraction;

namespace Application.Services.Localization;

public static class LocalizationServiceExtensions
{
    /// <summary>The product is Turkish-only (spec 0001: no multi-language UI).</summary>
    public const string ProductLocale = "tr";

    /// <summary>Resolves a message key in the product locale, independent of Accept-Language.</summary>
    public static Task<string> GetProductMessageAsync(
        this ILocalizationService localizationService,
        string key,
        string section
    ) => localizationService.GetLocalizedAsync(key, [ProductLocale], section);
}
