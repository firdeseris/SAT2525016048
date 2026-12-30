using System.Globalization;
using Resources;

namespace Localization;

public sealed class ResxLanguageCatalog
{
    public CultureInfo[] Cultures { get; } = CultureInfo.GetCultures(CultureTypes.AllCultures)
        .Where(culture => culture.Name.Length > 0 && File.Exists(Path.Combine(
            Path.GetDirectoryName(typeof(ResourceX).Assembly.Location)!, culture.Name,
            typeof(ResourceX).Assembly.GetName().Name + ".resources.dll")))
        .OrderBy(culture => culture.NativeName).ToArray();
}
