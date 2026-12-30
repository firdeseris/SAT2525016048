using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Resources;

namespace Localization;

public interface ILocalizedComponent
{
    void RefreshLocalization();
}

public sealed class CultureState
{
    private readonly object gate = new();
    private readonly List<WeakReference<ILocalizedComponent>> components = [];

    public CultureInfo Culture { get; private set; } = CultureInfo.CurrentUICulture;

    public bool SetCulture(string code)
    {
        var culture = CultureInfo.GetCultureInfo(code);
        if (culture.Name.Length == 0) return false;

        ILocalizedComponent[] active;
        lock (gate)
        {
            if (string.Equals(Culture.Name, culture.Name, StringComparison.OrdinalIgnoreCase)) return false;
            Culture = culture;
            active = components
                .Select(reference => reference.TryGetTarget(out var component) ? component : null)
                .Where(component => component is not null)
                .Cast<ILocalizedComponent>()
                .ToArray();
            components.RemoveAll(reference => !reference.TryGetTarget(out _));
        }

        foreach (var component in active) component.RefreshLocalization();
        return true;
    }

    internal void Register(ILocalizedComponent component)
    {
        lock (gate)
        {
            components.RemoveAll(reference => !reference.TryGetTarget(out _));
            components.Add(new(component));
        }
    }
}

public abstract class LocalizedComponentBase : ComponentBase, ILocalizedComponent
{
    [Inject] private CultureState CultureState { get; set; } = default!;
    [Inject] private IStringLocalizer<ResourceX> ErrorLocalizer { get; set; } = default!;

    private bool registered;

    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!registered)
        {
            CultureState.Register(this);
            registered = true;
        }

        return base.SetParametersAsync(parameters);
    }

    public void RefreshLocalization() => _ = InvokeAsync(StateHasChanged);

    protected string LocalizeError(string message, string fallbackKey)
    {
        const string roleNotFoundPrefix = "Role not found: ";
        if (message.StartsWith(roleNotFoundPrefix, StringComparison.Ordinal))
            return ErrorLocalizer["RoleNotFound", message[roleNotFoundPrefix.Length..]].Value;

        var localized = ErrorLocalizer[message];
        return localized.ResourceNotFound ? ErrorLocalizer[fallbackKey].Value : localized.Value;
    }
}

public abstract class LocalizedLayoutBase : LayoutComponentBase, ILocalizedComponent
{
    [Inject] private CultureState CultureState { get; set; } = default!;

    private bool registered;

    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!registered)
        {
            CultureState.Register(this);
            registered = true;
        }

        return base.SetParametersAsync(parameters);
    }

    public void RefreshLocalization() => _ = InvokeAsync(StateHasChanged);
}
