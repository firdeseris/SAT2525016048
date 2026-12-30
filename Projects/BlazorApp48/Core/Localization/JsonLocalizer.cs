using System.Globalization;
using Microsoft.Extensions.Localization;

namespace Localization;

public sealed class JsonLocalizer(LanguageFiles files, CultureState cultureState) : IStringLocalizer
{
    public const string DefaultLanguage = "tr";

    public LocalizedString this[string name]
    {
        get
        {
            var languages = files.Read();
            for (var culture = cultureState.Culture; culture.Name.Length > 0; culture = culture.Parent)
                if (languages.TryGetValue(culture.Name, out var words) &&
                    words.TryGetValue(name, out var text) && text.Length > 0)
                    return new(name, text);

            if (languages.TryGetValue(DefaultLanguage, out var defaults) &&
                defaults.TryGetValue(name, out var fallback) && fallback.Length > 0)
                return new(name, fallback);

            return new(name, name, resourceNotFound: true);
        }
    }

    public LocalizedString this[string name, params object[] arguments]
    {
        get
        {
            var text = this[name];
            return new(name, string.Format(cultureState.Culture, text.Value, arguments), text.ResourceNotFound);
        }
    }

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
    {
        var languages = files.Read();
        var culture = cultureState.Culture;
        var keys = new HashSet<string>(StringComparer.Ordinal);
        do
        {
            if (languages.TryGetValue(culture.Name, out var words)) keys.UnionWith(words.Keys);
            culture = culture.Parent;
        } while (includeParentCultures && culture.Name.Length > 0);

        if (includeParentCultures && languages.TryGetValue(DefaultLanguage, out var defaults))
            keys.UnionWith(defaults.Keys);
        return keys.Order(StringComparer.Ordinal).Select(key => this[key]);
    }
}
