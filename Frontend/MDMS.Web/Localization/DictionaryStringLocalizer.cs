using System.Globalization;
using Microsoft.Extensions.Localization;

namespace MDMS.Web.Localization;

/// <summary>
/// Provides <see cref="IStringLocalizer"/> instances backed by the in-memory English/Hindi catalog.
/// </summary>
public sealed class DictionaryStringLocalizerFactory : IStringLocalizerFactory
{
    public IStringLocalizer Create(Type resourceSource) => new DictionaryStringLocalizer();

    public IStringLocalizer Create(string baseName, string location) => new DictionaryStringLocalizer();
}

/// <summary>
/// Resolves localized strings for the current UI culture (<c>en</c> or <c>hi</c>).
/// </summary>
internal sealed class DictionaryStringLocalizer : IStringLocalizer
{
    public LocalizedString this[string name]
    {
        get
        {
            var found = Translations.TryGetValue(name, CultureInfo.CurrentUICulture, out var value);
            return new LocalizedString(name, value, resourceNotFound: !found);
        }
    }

    public LocalizedString this[string name, params object[] arguments]
    {
        get
        {
            var found = Translations.TryGetValue(name, CultureInfo.CurrentUICulture, out var format);
            var formatted = string.Format(CultureInfo.CurrentCulture, format, arguments);
            return new LocalizedString(name, formatted, resourceNotFound: !found);
        }
    }

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
    {
        var culture = CultureInfo.CurrentUICulture;
        return Translations.GetAll(culture)
            .Select(kvp => new LocalizedString(kvp.Key, kvp.Value, resourceNotFound: false));
    }
}
