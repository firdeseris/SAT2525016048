using System.Globalization;
using Microsoft.Extensions.Localization;
using Resources;

namespace Localization;

public sealed class RuntimeResxLocalizer : IStringLocalizer<ResourceX>
{
    private readonly IStringLocalizer localizer;
    private readonly CultureState cultureState;

    public RuntimeResxLocalizer(IStringLocalizerFactory factory, CultureState cultureState)
    {
        localizer = factory.Create(typeof(ResourceX));
        this.cultureState = cultureState;
    }

    public LocalizedString this[string name] => WithCulture(() => localizer[name]);

    public LocalizedString this[string name, params object[] arguments] =>
        WithCulture(() => localizer[name, arguments]);

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
        WithCulture(() => localizer.GetAllStrings(includeParentCultures).ToArray());

    private T WithCulture<T>(Func<T> action)
    {
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = cultureState.Culture;
        CultureInfo.CurrentUICulture = cultureState.Culture;
        try
        {
            return action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }
}
