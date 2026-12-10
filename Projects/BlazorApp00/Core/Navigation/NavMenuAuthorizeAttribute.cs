using Microsoft.AspNetCore.Authorization;

namespace Navigation;

public sealed class NavMenuAuthorizeAttribute : AuthorizeAttribute
{
    internal const string PolicyPrefix = "NavMenu:";

    // Policy adı URL'dir; roller her yetki değerlendirmesinde JSON'dan okunur.
    public NavMenuAuthorizeAttribute(string url) => Policy = PolicyPrefix + NavMenuService.NormalizeUrl(url);
}
