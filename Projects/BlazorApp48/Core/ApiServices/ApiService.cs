using System.Net.Http.Json;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Resources;

namespace ApiServices;

// Yerel istekler geçerli Blazor adresine gider; dağıtım gerekirse Api:BaseUrl ile bunu geçersiz kılabilir.
public sealed class ApiService(
    IHttpClientFactory factory,
    IConfiguration configuration,
    ApiSessionState session,
    NavigationManager navigationManager,
    IHostEnvironment environment,
    IStringLocalizer<ResourceX> localizer)
{
    public async Task<T> SendAsync<T>(
        HttpMethod method,
        string path,
        HttpContent? content = null,
        CancellationToken token = default)
    {
        var configuredBaseUrl = configuration["Api:BaseUrl"];
        var baseUrl = string.IsNullOrWhiteSpace(configuredBaseUrl)
            ? navigationManager.BaseUri
            : configuredBaseUrl;
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var address)
            || address.Scheme is not ("http" or "https"))
        {
            throw new InvalidOperationException(localizer["InvalidApiBaseAddress"].Value);
        }

        var baseAddress = new Uri(address.AbsoluteUri.TrimEnd('/') + "/");
        var requestAddress = new Uri(baseAddress, path);
        if (!baseAddress.IsBaseOf(requestAddress) || requestAddress.UserInfo.Length > 0)
            throw new InvalidOperationException(localizer["InvalidApiRequestTarget"].Value);
        if (string.IsNullOrEmpty(session.CookieHeader))
            throw new UnauthorizedAccessException(localizer["ApiSignInRequired"].Value);

        using var client = factory.CreateClient("MunicipalityApi");
        using var request = new HttpRequestMessage(method, requestAddress);
        request.Headers.Add("Cookie", session.CookieHeader);
        request.Content = content;
        using var response = await client.SendAsync(request, token);
        if (!response.IsSuccessStatusCode)
        {
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                throw new UnauthorizedAccessException(localizer["ApiSessionExpired"].Value);
            if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                throw new UnauthorizedAccessException(localizer["ApiPermissionDenied"].Value);

            var message = localizer["ApiRequestFailed", (int)response.StatusCode].Value;
            if ((int)response.StatusCode is >= 300 and < 400
                && response.Headers.Location is { } location)
            {
                var target = new Uri(request.RequestUri!, location);
                if (target.AbsolutePath.EndsWith("/Account/Login", StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedAccessException(localizer["ApiSessionExpired"].Value);
                message += " " + localizer["ApiRedirected", target.GetLeftPart(UriPartial.Path)].Value;
            }

            var mediaType = response.Content.Headers.ContentType?.MediaType;
            if (mediaType == "application/json" && response.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                try
                {
                    var error = await response.Content.ReadFromJsonAsync<ApiResult>(cancellationToken: token);
                    if (!string.IsNullOrWhiteSpace(error?.Message))
                    {
                        message += " " + error.Message;
                    }
                }
                catch (System.Text.Json.JsonException)
                {
                }
            }
            else if (mediaType == "application/problem+json")
            {
                try
                {
                    using var problem = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonDocument>(
                        cancellationToken: token);
                    if (problem?.RootElement is { ValueKind: System.Text.Json.JsonValueKind.Object } root)
                    {
                        var details = new List<string>();
                        if (root.TryGetProperty("detail", out var detail)
                            && detail.ValueKind == System.Text.Json.JsonValueKind.String
                            && !string.IsNullOrWhiteSpace(detail.GetString()))
                            details.Add(detail.GetString()!);
                        if (root.TryGetProperty("errors", out var errors)
                            && errors.ValueKind == System.Text.Json.JsonValueKind.Object)
                        {
                            foreach (var error in errors.EnumerateObject())
                            {
                                string?[] messages = error.Value.ValueKind == System.Text.Json.JsonValueKind.Array
                                    ? error.Value.EnumerateArray()
                                        .Where(value => value.ValueKind == System.Text.Json.JsonValueKind.String)
                                        .Select(value => value.GetString())
                                        .Where(value => !string.IsNullOrWhiteSpace(value))
                                        .ToArray()
                                    : Array.Empty<string?>();
                                if (messages.Length > 0)
                                    details.Add($"{error.Name}: {string.Join(", ", messages)}");
                            }
                        }
                        if (details.Count == 0
                            && root.TryGetProperty("title", out var title)
                            && title.ValueKind == System.Text.Json.JsonValueKind.String
                            && !string.IsNullOrWhiteSpace(title.GetString()))
                            details.Add(title.GetString()!);
                        if (details.Count > 0)
                            message += " " + string.Join(" | ", details);
                    }
                }
                catch (System.Text.Json.JsonException)
                {
                }
            }
            else if (environment.IsDevelopment() && (mediaType is "text/html" or "text/plain"))
            {
                try
                {
                    var body = await response.Content.ReadAsStringAsync(token);
                    if (mediaType == "text/html")
                    {
                        body = Regex.Replace(body, "<(script|style)\\b[^>]*>.*?</\\1>", " ",
                            RegexOptions.IgnoreCase | RegexOptions.Singleline);
                        body = Regex.Replace(body, "<[^>]+>", " ");
                    }

                    body = Regex.Replace(WebUtility.HtmlDecode(body), @"\s+", " ").Trim();
                    if (!string.IsNullOrWhiteSpace(body))
                    {
                        const int maxDiagnosticLength = 1600;
                        message += " " + body[..Math.Min(body.Length, maxDiagnosticLength)];
                    }
                }
                catch (IOException)
                {
                }
            }

            throw new HttpRequestException(message, null, response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: token)
            ?? throw new InvalidOperationException(localizer["ApiEmptyResponse"].Value);
    }

    public Task<T> GetAsync<T>(string path) => SendAsync<T>(HttpMethod.Get, path);

    public Task<T> PostAsync<T>(string path, object value) =>
        SendAsync<T>(HttpMethod.Post, path, JsonContent.Create(value));

    public Task<T> PutAsync<T>(string path, object value) =>
        SendAsync<T>(HttpMethod.Put, path, JsonContent.Create(value));

    public Task<T> DeleteAsync<T>(string path) => SendAsync<T>(HttpMethod.Delete, path);

}
