using System.Reflection;
namespace EFClasses;
// Tabloya özel alan adı, başlık ve görüntüleme/yazma kuralları.
 
public sealed record EFColumn<T>(
 
    string Property,
 
    string Title,
 
    bool Editable = false,
 
    bool Filterable = true,
 
    Func<T, string?>? Display = null)
 
{
 
    public string Text(T item)
 
    {
 
        if (Display is not null)
 
            return Display(item) ?? "";
 
        object? value = item;
 
        foreach (var part in Property.Split('.'))
 
            value = value?.GetType().GetProperty(part)?.GetValue(value);
 
        return Convert.ToString(value) ?? "";
 
    }
    public void CopyValue(T target, T source)
 
    {
 
        if (!Editable) return;
 
        // Gezinme, kimlik ve denetim alanları düzenleme listesine alınmaz.
 
        if (Property.Contains('.') || Property is "Id" or "CreatedBy" or "CreatedDateTime")
 
            throw new InvalidOperationException("Bu alan düzenlenemez.");
 
        var property = typeof(T).GetProperty(Property, BindingFlags.Public | BindingFlags.Instance)
 
            ?? throw new InvalidOperationException("Alan bulunamadı.");
 
        property.SetValue(target, property.GetValue(source));
 
    }
 
}
