using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Localization;

namespace Localization;

public static class ResxLocalizationEndpoints
{
    public static void MapResxLanguageEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/culture/resx", async (HttpContext context, ResxLanguageCatalog languages, IAntiforgery antiforgery) =>
        {
            try { await antiforgery.ValidateRequestAsync(context); }
            catch (AntiforgeryValidationException) { return Results.BadRequest("The request could not be verified."); }
            var form = await context.Request.ReadFormAsync();
            var code = form["culture"].ToString();
            if (!languages.Cultures.Any(x => x.Name == code)) return Results.BadRequest("Language not found.");
            var returnUrl = form["returnUrl"].FirstOrDefault() ?? "/";
            if (!returnUrl.StartsWith('/') || returnUrl.Length > 1 && returnUrl[1] is '/' or '\\' || returnUrl.Any(char.IsControl))
                return Results.BadRequest("The return URL must be local.");

            context.Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(code)), new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = context.Request.IsHttps,
                    Path = context.Request.PathBase.HasValue ? context.Request.PathBase.Value : "/"
                });
            return Results.LocalRedirect(returnUrl);
        });
    }
}
