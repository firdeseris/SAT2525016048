using Attributes;
using Microsoft.Extensions.Localization;

namespace Extensions;

public static class LocalizationExtensions
{
    public static string DisplayText(this Enum value, IStringLocalizer localizer)
    {
        var key = value.GetAttribute<LocalizationAttribute>()?.Key ?? value.ToString();
        var text = localizer[key];
        return text.ResourceNotFound ? value.DisplayText() : text.Value;
    }

    public static string DisplaySymbolText(this Enum value, IStringLocalizer localizer)
        => $"{value.Symbol()} {value.DisplayText(localizer)}";
}
