namespace Attributes;

[AttributeUsage(AttributeTargets.Field)]
public sealed class LocalizationAttribute(string key, string? defaultText = null) : DisplayTextAttribute(defaultText ?? key)
{
    public string Key { get; } = key;
}
